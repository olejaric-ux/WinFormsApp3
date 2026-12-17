using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WinFormsApp3.Models;

namespace WinFormsApp3.Data
{
    public class UserRepository
    {
        public async Task<AppUser?> AuthenticateAsync(string login, string pass)
        {
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT user_id, login, full_name, role_id FROM users WHERE login=@l AND password_hash=@h AND is_active=TRUE", c);
            cmd.Parameters.AddWithValue("l", login.Trim()); cmd.Parameters.AddWithValue("h", Db.HashPassword(pass));
            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return null;
            return r.GetInt32(3) switch
            {
                1 => new Administrator(r.GetInt32(0), r.GetString(1), r.GetString(2)),
                2 => new Storekeeper(r.GetInt32(0), r.GetString(1), r.GetString(2)),
                _ => new Manager(r.GetInt32(0), r.GetString(1), r.GetString(2))
            };
        }

        public async Task<List<(int Id, string Login, string FullName, string RoleName, bool IsActive)>> GetAllAsync()
        {
            var list = new List<(int, string, string, string, bool)>();
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT u.user_id, u.login, u.full_name, r.role_name, u.is_active FROM users u JOIN roles r ON r.role_id=u.role_id ORDER BY u.user_id", c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add((r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetBoolean(4)));
            return list;
        }

        public async Task AddUserAsync(string login, string pass, string name, int roleId)
        {
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("INSERT INTO users (login, password_hash, full_name, role_id) VALUES (@l, @h, @n, @r)", c);
            cmd.Parameters.AddWithValue("l", login.Trim()); cmd.Parameters.AddWithValue("h", Db.HashPassword(pass));
            cmd.Parameters.AddWithValue("n", name.Trim()); cmd.Parameters.AddWithValue("r", roleId);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public class WarehouseRepository
    {
        public async Task<List<Warehouse>> GetAllAsync()
        {
            var list = new List<Warehouse>();
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT warehouse_id, name, COALESCE(address,'') FROM warehouses ORDER BY warehouse_id", c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add(new Warehouse { Id = r.GetInt32(0), Name = r.GetString(1), Address = r.GetString(2) });
            return list;
        }

        public async Task<List<(string Warehouse, long BooksCount, long TotalCopies)>> GetSummaryAsync()
        {
            var list = new List<(string, long, long)>();
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT w.name, COUNT(b.book_id), COALESCE(SUM(b.quantity),0) FROM warehouses w LEFT JOIN books b ON b.warehouse_id=w.warehouse_id GROUP BY w.warehouse_id, w.name ORDER BY w.warehouse_id", c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add((r.GetString(0), r.GetInt64(1), r.GetInt64(2)));
            return list;
        }
    }

    public class BookRepository
    {
        public async Task<List<Book>> SearchAsync(string q = "", int? whId = null)
        {
            var list = new List<Book>();
            await using var c = Db.CreateConnection();
            await c.OpenAsync();
            const string sql = @"SELECT b.book_id, b.isbn, b.title, b.author_id, a.full_name, b.publisher_id, p.name,
                                b.category_id, cat.name, b.warehouse_id, w.name, b.year_published,
                                b.price, b.quantity, b.min_quantity, COALESCE(b.shelf,'')
                         FROM books b
                         JOIN authors a ON a.author_id = b.author_id
                         JOIN publishers p ON p.publisher_id = b.publisher_id
                         JOIN categories cat ON cat.category_id = b.category_id
                         JOIN warehouses w ON w.warehouse_id = b.warehouse_id
                         WHERE (b.title ILIKE '%'||@q||'%' OR a.full_name ILIKE '%'||@q||'%' OR b.isbn ILIKE '%'||@q||'%')
                           AND (@w IS NULL OR b.warehouse_id = @w)
                         ORDER BY b.title";
            await using var cmd = new NpgsqlCommand(sql, c);
            cmd.Parameters.AddWithValue("q", q.Trim());
            cmd.Parameters.Add(new NpgsqlParameter("w", NpgsqlTypes.NpgsqlDbType.Integer) { Value = (object?)whId ?? DBNull.Value });
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                list.Add(new Book
                {
                    Id = r.GetInt32(0),
                    Isbn = r.GetString(1),
                    Title = r.GetString(2),
                    AuthorId = r.GetInt32(3),
                    AuthorName = r.GetString(4),
                    PublisherId = r.GetInt32(5),
                    PublisherName = r.GetString(6),
                    CategoryId = r.GetInt32(7),
                    CategoryName = r.GetString(8),
                    WarehouseId = r.GetInt32(9),
                    WarehouseName = r.GetString(10),
                    YearPublished = r.GetInt32(11),
                    Price = r.GetDecimal(12),
                    Quantity = r.GetInt32(13),
                    MinQuantity = r.GetInt32(14),
                    Shelf = r.GetString(15)
                });
            }
            return list;
        }


        public async Task<bool> ExistsIsbnAsync(string isbn, int excludeId = 0)
        {
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM books WHERE isbn=@i AND book_id<>@id", c);
            cmd.Parameters.AddWithValue("i", isbn.Trim()); cmd.Parameters.AddWithValue("id", excludeId);
            return (long)(await cmd.ExecuteScalarAsync())! > 0;
        }

        public async Task SaveAsync(Book b)
        {
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            string sql = b.Id == 0
                ? "INSERT INTO books (isbn,title,author_id,publisher_id,category_id,warehouse_id,year_published,price,quantity,min_quantity,shelf) VALUES (@i,@t,@a,@p,@cat,@w,@y,@pr,@q,@m,@s)"
                : "UPDATE books SET isbn=@i,title=@t,author_id=@a,publisher_id=@p,category_id=@cat,warehouse_id=@w,year_published=@y,price=@pr,min_quantity=@m,shelf=@s WHERE book_id=@id";
            await using var cmd = new NpgsqlCommand(sql, c);
            cmd.Parameters.AddWithValue("id", b.Id); cmd.Parameters.AddWithValue("i", b.Isbn.Trim()); cmd.Parameters.AddWithValue("t", b.Title.Trim());
            cmd.Parameters.AddWithValue("a", b.AuthorId); cmd.Parameters.AddWithValue("p", b.PublisherId); cmd.Parameters.AddWithValue("cat", b.CategoryId);
            cmd.Parameters.AddWithValue("w", b.WarehouseId); cmd.Parameters.AddWithValue("y", b.YearPublished); cmd.Parameters.AddWithValue("pr", b.Price);
            cmd.Parameters.AddWithValue("q", b.Quantity); cmd.Parameters.AddWithValue("m", b.MinQuantity); cmd.Parameters.AddWithValue("s", b.Shelf.Trim());
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteAsync(int id)
        {
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("DELETE FROM books WHERE book_id=@id", c);
            cmd.Parameters.AddWithValue("id", id); await cmd.ExecuteNonQueryAsync();
        }

        public async Task<List<LookupItem>> GetLookupAsync(string sql)
        {
            var list = new List<LookupItem>();
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }
    }

    public class MovementRepository
    {
        public async Task AddMovementAsync(StockMovement m)
        {
            await using var c = Db.CreateConnection(); await c.OpenAsync();
            await using var cmd = new NpgsqlCommand("INSERT INTO stock_movements (book_id,warehouse_id,user_id,movement_type,quantity,comment) VALUES (@b,@w,@u,@t,@q,@c)", c);
            cmd.Parameters.AddWithValue("b", m.BookId); cmd.Parameters.AddWithValue("w", m.WarehouseId); cmd.Parameters.AddWithValue("u", m.UserId);
            cmd.Parameters.AddWithValue("t", m.MovementType); cmd.Parameters.AddWithValue("q", m.Quantity); cmd.Parameters.AddWithValue("c", m.Comment.Trim());
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
