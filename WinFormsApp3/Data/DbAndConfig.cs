using Npgsql;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WinFormsApp3.Data
{
    public static class MovementTypes
    {
        public const string In = "IN";
        public const string Out = "OUT";
        public const string WriteOff = "WRITE_OFF";
    }

    public static class Config
    {
        public static string GetConnectionString()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (File.Exists(path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionString", out var cs))
                    return cs.GetString()!;
            }
            return "Host=localhost;Port=5432;Database=book_warehouse;Username=postgres;Password=123456789";
        }
    }

    public static class Db
    {
        public static NpgsqlConnection CreateConnection() => new(Config.GetConnectionString());

        public static string HashPassword(string password) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant();
    }

    public record LookupItem(int Id, string Name) { public override string ToString() => Name; }
}
