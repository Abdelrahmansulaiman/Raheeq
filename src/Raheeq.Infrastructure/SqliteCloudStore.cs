using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Raheeq.Core;

namespace Raheeq.Infrastructure;

public sealed class SqliteCloudStore(DbContextOptions<RaheeqDbContext> options, string stateDirectory) : ICloudLocalStore
{
    private bool backedUp;
    public async Task PrepareBackupAsync(CancellationToken ct)
    {
        if (backedUp) return;
        Directory.CreateDirectory(stateDirectory);
        var dayPrefix = $"before-cloud-{DateTime.UtcNow:yyyyMMdd}";
        if (Directory.EnumerateFiles(stateDirectory, dayPrefix + "-*.db").Any()) { backedUp = true; return; }
        var backup = Path.Combine(stateDirectory, $"{dayPrefix}-{Guid.NewGuid():N}.db");
        await using var db = new RaheeqDbContext(options);
        await db.Database.OpenConnectionAsync(ct);
        var temporary = backup + ".tmp";
        try
        {
            await using (var dest = new SqliteConnection("Data Source=" + temporary))
            {
                await dest.OpenAsync(ct);
                ((SqliteConnection)db.Database.GetDbConnection()).BackupDatabase(dest);
            }
            File.Move(temporary, backup);
        }
        finally { File.Delete(temporary); }
        backedUp = true;
    }
    public async Task<IReadOnlyList<CloudRow>> ReadAsync(CancellationToken ct)
    {
        await using var db = new RaheeqDbContext(options);
        var sync = new SyncPayload(
            await db.Orders.AsNoTracking().Include(x => x.Lines).Include(x => x.Gifts).ToListAsync(ct),
            await db.Expenses.AsNoTracking().ToListAsync(ct), await db.Purchases.AsNoTracking().ToListAsync(ct), [], null);
        var result = CloudRowCodec.Encode(sync).ToList();
        var (settings, mountain, flower) = await GetPreferencesAsync(db, ct);
        if (settings is not null && mountain is not null && flower is not null)
            result.Add(CloudRowCodec.Make("preferences", CloudRowCodec.PreferencesId, BuildPreferences(settings, mountain, flower)));
        return result;
    }
    public async Task<bool> ApplyAsync(CloudRow row, CloudRow? expectedLocal, CancellationToken ct)
    {
        var (kind, id) = CloudRowCodec.Parse(row.Key);
        await using var db = new RaheeqDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        bool Matches<T>(T? value) where T : class => value is null ? expectedLocal is null : CloudRowCodec.Make(kind, id, value).Hash == expectedLocal?.Hash;
        switch (kind)
        {
            case "order":
                var incoming = CloudRowCodec.Read<Order>(row);
                if (incoming.Id != id) throw new InvalidDataException("Order ID mismatch");
                var current = await db.Orders.Include(x => x.Lines).Include(x => x.Gifts).SingleOrDefaultAsync(x => x.Id == id, ct);
                if (!Matches(current)) return false;
                if (current is null) db.Orders.Add(incoming);
                else
                {
                    db.Entry(current).CurrentValues.SetValues(incoming);
                    foreach (var line in current.Lines.ToArray())
                    {
                        var replacement = incoming.Lines.SingleOrDefault(x => x.Id == line.Id);
                        if (replacement is null) current.Lines.Remove(line);
                        else db.Entry(line).CurrentValues.SetValues(replacement);
                    }
                    foreach (var added in incoming.Lines.Where(x => !current.Lines.Any(l => l.Id == x.Id))) current.Lines.Add(added);
                    if (!current.Gifts.Select(x => JsonSerializer.Serialize(x, CloudRowCodec.Json)).SequenceEqual(incoming.Gifts.Select(x => JsonSerializer.Serialize(x, CloudRowCodec.Json))))
                    {
                        current.Gifts.Clear();
                        current.Gifts.AddRange(incoming.Gifts);
                    }
                }
                break;
            case "expense":
                var expense = CloudRowCodec.Read<Expense>(row);
                if (expense.Id != id) throw new InvalidDataException("Expense ID mismatch");
                var oldExpense = await db.Expenses.SingleOrDefaultAsync(x => x.Id == id, ct);
                if (!Matches(oldExpense)) return false;
                if (oldExpense is null) db.Expenses.Add(expense); else db.Entry(oldExpense).CurrentValues.SetValues(expense);
                break;
            case "preferences":
                var prefs = CloudRowCodec.Read<CloudBusinessPreferences>(row);
                var (settings, mountain, flower) = await GetPreferencesAsync(db, ct);
                if (settings is null || mountain is null || flower is null || !Matches(BuildPreferences(settings, mountain, flower))) return false;
                settings.DefaultAcquisitionCost = prefs.AcquisitionCostPerKg;
                settings.DailyAdvertisingBudget = prefs.DailyAdvertisingBudget;
                settings.Version++; settings.UpdatedAt = DateTimeOffset.UtcNow;
                mountain.RetailPricePerKg = prefs.MountainRetailPrice;
                mountain.WholesalePricePerKg = prefs.MountainWholesalePrice;
                flower.RetailPricePerKg = prefs.WildflowerRetailPrice;
                flower.WholesalePricePerKg = prefs.WildflowerWholesalePrice;
                foreach (var product in new[] { mountain, flower }) { product.Version++; product.UpdatedAt = DateTimeOffset.UtcNow; }
                break;
            case "purchase":
                var purchase = CloudRowCodec.Read<Purchase>(row);
                if (purchase.Id != id) throw new InvalidDataException("Purchase ID mismatch");
                var oldPurchase = await db.Purchases.SingleOrDefaultAsync(x => x.Id == id, ct);
                if (!Matches(oldPurchase)) return false;
                if (oldPurchase is null)
                {
                    if (!purchase.IsDeleted)
                    {
                        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == purchase.ProductId, ct);
                        if (product is null || purchase.QuantityKg <= 0 || purchase.AcquisitionCostPerKg < 0 ||
                            await db.InventoryMovements.AnyAsync(x => x.PurchaseId == id, ct)) return false;
                        product.AcquisitionCostPerKg = InventoryCalculator.WeightedAverageCost(product.InventoryKg,
                            product.AcquisitionCostPerKg, purchase.QuantityKg, purchase.AcquisitionCostPerKg);
                        product.InventoryKg += purchase.QuantityKg;
                        db.InventoryMovements.Add(new() { ProductId = product.Id, PurchaseId = id,
                            Type = InventoryMovementType.Purchase, QuantityKg = purchase.QuantityKg,
                            UnitCost = purchase.AcquisitionCostPerKg });
                    }
                    db.Purchases.Add(purchase);
                }
                else
                {
                    // Existing app has no compensating purchase movement. Refuse stock-changing edits
                    // instead of altering historical cost or adding a second movement.
                    if (purchase.ProductId != oldPurchase.ProductId || purchase.QuantityKg != oldPurchase.QuantityKg ||
                        purchase.AcquisitionCostPerKg != oldPurchase.AcquisitionCostPerKg || purchase.IsDeleted != oldPurchase.IsDeleted) return false;
                    db.Entry(oldPurchase).CurrentValues.SetValues(purchase);
                }
                break;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
    private static async Task<(BusinessSettings?, Product?, Product?)> GetPreferencesAsync(RaheeqDbContext db, CancellationToken ct) =>
        (await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct),
            await db.Products.SingleOrDefaultAsync(x => x.Id == CloudRowCodec.MountainId, ct),
            await db.Products.SingleOrDefaultAsync(x => x.Id == CloudRowCodec.WildflowerId, ct));
    private static CloudBusinessPreferences BuildPreferences(BusinessSettings settings, Product mountain, Product flower) => new(
        settings.DefaultAcquisitionCost, settings.DailyAdvertisingBudget, mountain.RetailPricePerKg, mountain.WholesalePricePerKg,
        flower.RetailPricePerKg, flower.WholesalePricePerKg);
    private string BaselinePath(string scope) => Path.Combine(stateDirectory, "baseline-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(scope))) + ".json");
    public async Task<Dictionary<string, string>> ReadBaselineAsync(string scope, CancellationToken ct)
    {
        var path = BaselinePath(scope);
        if (!File.Exists(path)) return [];
        return JsonSerializer.Deserialize<Dictionary<string, string>>(await File.ReadAllTextAsync(path, ct)) ?? throw new InvalidDataException("Invalid cloud baseline");
    }
    public async Task SaveBaselineAsync(string scope, IReadOnlyDictionary<string, string> baseline, CancellationToken ct)
    {
        Directory.CreateDirectory(stateDirectory);
        var path = BaselinePath(scope);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(baseline), ct); File.Move(temp, path, overwrite: true); }
        finally { File.Delete(temp); }
    }
}
