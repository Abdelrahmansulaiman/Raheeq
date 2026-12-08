using Microsoft.EntityFrameworkCore;

namespace Raheeq.Infrastructure;

public static class DatabaseBootstrap
{
    public static string DataRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Raheeq");
    public static string DatabasePath => Path.Combine(DataRoot, "Data", "raheeq.db");

    public static DbContextOptions<RaheeqDbContext> CreateOptions()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        return new DbContextOptionsBuilder<RaheeqDbContext>().UseSqlite($"Data Source={DatabasePath}").Options;
    }

    public static async Task InitializeAsync()
    {
        await using var db = new RaheeqDbContext(CreateOptions());
        await db.Database.EnsureCreatedAsync();
        await EnsureOrderColumnsAsync(db);
        await EnsureSynchronizationColumnsAsync(db);
        await EnsureDailyBackupAsync();
    }

    private static async Task EnsureSynchronizationColumnsAsync(RaheeqDbContext db)
    {
        var additions = new (string Table, string Column, string Definition)[]
        {
            ("Products", "Version", "INTEGER NOT NULL DEFAULT 1"),
            ("Products", "UpdatedAt", "TEXT NOT NULL DEFAULT '2000-01-01T00:00:00+00:00'"),
            ("Products", "IsDeleted", "INTEGER NOT NULL DEFAULT 0"),
            ("Settings", "Version", "INTEGER NOT NULL DEFAULT 1"),
            ("Settings", "UpdatedAt", "TEXT NOT NULL DEFAULT '2000-01-01T00:00:00+00:00'")
        };
        await db.Database.OpenConnectionAsync();
        foreach (var item in additions)
        {
            await using var alter = db.Database.GetDbConnection().CreateCommand();
            alter.CommandText = $"ALTER TABLE {item.Table} ADD COLUMN {item.Column} {item.Definition}";
            try { await alter.ExecuteNonQueryAsync(); }
            catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.SqliteErrorCode == 1 && ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase)) { }
        }
        await db.Database.CloseConnectionAsync();
    }

    private static async Task EnsureDailyBackupAsync()
    {
        if (!File.Exists(DatabasePath)) return;
        var dir = Path.Combine(DataRoot, "Backups"); Directory.CreateDirectory(dir);
        var today = DateTime.Now.ToString("yyyyMMdd");
        if (!Directory.EnumerateFiles(dir, $"raheeq-{today}-*.db").Any())
        {
            var target = Path.Combine(dir, $"raheeq-{DateTime.Now:yyyyMMdd-HHmmss}.db");
            await using var source = File.Open(DatabasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            await using var destination = File.Create(target);
            await source.CopyToAsync(destination);
        }
        foreach (var old in Directory.EnumerateFiles(dir, "raheeq-*.db").OrderByDescending(File.GetLastWriteTimeUtc).Skip(30))
            File.Delete(old);
    }

    private static async Task EnsureOrderColumnsAsync(RaheeqDbContext db)
    {
        var additions = new Dictionary<string, string>
        {
            ["OrderNumber"] = "TEXT NOT NULL DEFAULT ''",
            ["CreatedAt"] = "TEXT NOT NULL DEFAULT '2000-01-01T00:00:00+00:00'",
            ["DeliveryDate"] = "TEXT NULL",
            ["PaymentDate"] = "TEXT NULL",
            ["Address"] = "TEXT NULL",
            ["AdvertisingSource"] = "TEXT NULL",
            ["DeliveryResponsibility"] = "INTEGER NOT NULL DEFAULT 0"
        };
        await db.Database.OpenConnectionAsync();
        foreach (var addition in additions)
        {
            await using var alter = db.Database.GetDbConnection().CreateCommand();
            alter.CommandText = $"ALTER TABLE Orders ADD COLUMN {addition.Key} {addition.Value}";
            try { await alter.ExecuteNonQueryAsync(); }
            catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.SqliteErrorCode == 1 && ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase)) { }
        }
        await db.Database.CloseConnectionAsync();
    }

    public static async Task<string> BackupAsync()
    {
        var dir = Path.Combine(DataRoot, "Backups"); Directory.CreateDirectory(dir);
        var target = Path.Combine(dir, $"raheeq-{DateTime.Now:yyyyMMdd-HHmmss}.db");
        await using var source = File.Open(DatabasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        await using var destination = File.Create(target);
        await source.CopyToAsync(destination);
        return target;
    }
}
