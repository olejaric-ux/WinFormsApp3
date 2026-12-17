using System.Collections.Generic;
using System.Text;

namespace WinFormsApp3.Models
{
    public enum AppOperation { ViewCatalog, EditBook, DeleteBook, MoveStock, ViewReports, ManageUsers }

    public abstract class AppUser
    {
        public int Id { get; }
        public string Login { get; }
        public string FullName { get; }
        public bool IsActive { get; }

        protected AppUser(int id, string login, string fullName, bool isActive = true)
        {
            Id = id; Login = login; FullName = fullName; IsActive = isActive;
        }

        public abstract string RoleName { get; }
        public abstract bool HasAccess(AppOperation operation);
    }

    public class Administrator : AppUser
    {
        public Administrator(int id, string l, string n, bool a = true) : base(id, l, n, a) { }
        public override string RoleName => "Администратор";
        public override bool HasAccess(AppOperation operation) => true;
    }

    public class Storekeeper : AppUser
    {
        public Storekeeper(int id, string l, string n, bool a = true) : base(id, l, n, a) { }
        public override string RoleName => "Кладовщик";
        public override bool HasAccess(AppOperation op) =>
            op is AppOperation.ViewCatalog or AppOperation.EditBook or AppOperation.MoveStock or AppOperation.ViewReports;
    }

    public class Manager : AppUser
    {
        public Manager(int id, string l, string n, bool a = true) : base(id, l, n, a) { }
        public override string RoleName => "Менеджер";
        public override bool HasAccess(AppOperation op) =>
            op is AppOperation.ViewCatalog or AppOperation.ViewReports;
    }

    public abstract class Report
    {
        public abstract string Title { get; }
        public abstract string BuildText(IEnumerable<Book> books);
    }

    public class LowStockReport : Report
    {
        public override string Title => "Отчёт по книгам с низким остатком (дефицит)";

        public override string BuildText(IEnumerable<Book> books)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Title.ToUpperInvariant());
            sb.AppendLine(new string('-', 55));
            int count = 0;
            foreach (var b in books)
            {
                if (b.IsLowStock)
                {
                    int shortage = b.MinQuantity - b.Quantity;
                    sb.AppendLine($"• [{b.WarehouseName}] {b.Title} ({b.AuthorName})");
                    sb.AppendLine($"  Остаток: {b.Quantity} шт. | Мин.: {b.MinQuantity} шт. | Дефицит: {shortage} шт.");
                    count++;
                }
            }
            if (count == 0) sb.AppendLine("Дефицитных позиций не обнаружено.");
            return sb.ToString();
        }
    }
}
