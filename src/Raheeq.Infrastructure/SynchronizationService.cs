using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Raheeq.Core;

namespace Raheeq.Infrastructure;

public sealed class SynchronizationService(DbContextOptions<RaheeqDbContext> options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<SyncPushResponse> PushAsync(SyncPayload payload, CancellationToken ct = default)
    {
        var acknowledged = new List<Guid>();
        var conflicts = new List<Guid>();
        await using var db = new RaheeqDbContext(options);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var incoming in payload.Orders)
        {
            var current = await db.Orders.Include(x => x.Lines).Include(x => x.Gifts).SingleOrDefaultAsync(x => x.Id == incoming.Id, ct);
            if (current is null) db.Orders.Add(incoming);
            else if (EquivalentOrder(current, incoming)) { acknowledged.Add(incoming.Id); continue; }
            else if (incoming.Version > current.Version)
            {
                db.Entry(current).CurrentValues.SetValues(incoming);
                db.RemoveRange(current.Lines); db.RemoveRange(current.Gifts);
                current.Lines = incoming.Lines; current.Gifts = incoming.Gifts;
            }
            else { conflicts.Add(incoming.Id); continue; }
            acknowledged.Add(incoming.Id);
        }
        await MergeAsync(db, db.Expenses, payload.Expenses, x => x.Id, x => x.Version, acknowledged, conflicts, ct);
        await MergeAsync(db, db.Purchases, payload.Purchases, x => x.Id, x => x.Version, acknowledged, conflicts, ct);
        await MergeAsync(db, db.Products, payload.Products, x => x.Id, x => x.Version, acknowledged, conflicts, ct);

        if (payload.Settings is not null)
        {
            var current = await db.Settings.SingleAsync(x => x.Id == 1, ct);
            if (Equivalent(current, payload.Settings)) { }
            else if (payload.Settings.Version > current.Version) db.Entry(current).CurrentValues.SetValues(payload.Settings);
            else conflicts.Add(SettingsConflictId);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(acknowledged, conflicts, Cursor());
    }

    public async Task<SyncPullResponse> PullAsync(CancellationToken ct = default)
    {
        await using var db = new RaheeqDbContext(options);
        var payload = new SyncPayload(
            await db.Orders.AsNoTracking().Include(x => x.Lines).Include(x => x.Gifts).ToListAsync(ct),
            await db.Expenses.AsNoTracking().ToListAsync(ct),
            await db.Purchases.AsNoTracking().ToListAsync(ct),
            await db.Products.AsNoTracking().ToListAsync(ct),
            await db.Settings.AsNoTracking().SingleAsync(x => x.Id == 1, ct));
        var cursor = Cursor();
        return new(payload with { Cursor = cursor }, cursor);
    }

    private static async Task MergeAsync<TEntity>(DbContext db, DbSet<TEntity> set, IEnumerable<TEntity> incomingRows,
        Func<TEntity, Guid> id, Func<TEntity, long> version, List<Guid> acknowledged, List<Guid> conflicts, CancellationToken ct)
        where TEntity : class
    {
        foreach (var incoming in incomingRows)
        {
            var key = id(incoming);
            var current = await set.FindAsync([key], ct);
            if (current is null) set.Add(incoming);
            else if (Equivalent(current, incoming)) { acknowledged.Add(key); continue; }
            else if (version(incoming) > version(current)) db.Entry(current).CurrentValues.SetValues(incoming);
            else { conflicts.Add(key); continue; }
            acknowledged.Add(key);
        }
    }

    private static bool Equivalent<T>(T left, T right) => JsonSerializer.Serialize(left, JsonOptions) == JsonSerializer.Serialize(right, JsonOptions);
    private static bool EquivalentOrder(Order a, Order b) => a.Id == b.Id && a.Version == b.Version && a.OrderNumber == b.OrderNumber && a.Date == b.Date && a.CustomerName == b.CustomerName && a.Phone == b.Phone && a.Address == b.Address && a.Region == b.Region && a.AdvertisingSource == b.AdvertisingSource && a.SaleType == b.SaleType && a.Status == b.Status && a.PaymentStatus == b.PaymentStatus && a.Discount == b.Discount && a.ActualDeliveryCost == b.ActualDeliveryCost && a.DeliveryChargedToCustomer == b.DeliveryChargedToCustomer && a.DeliveryResponsibility == b.DeliveryResponsibility && a.OtherDirectExpenses == b.OtherDirectExpenses && a.AmountCollected == b.AmountCollected && a.Notes == b.Notes && a.IsDeleted == b.IsDeleted && a.Lines.Count == b.Lines.Count && a.Lines.Zip(b.Lines).All(x => x.First.Id == x.Second.Id && x.First.ProductId == x.Second.ProductId && x.First.ProductName == x.Second.ProductName && x.First.QuantityKg == x.Second.QuantityKg && x.First.SellingPricePerKg == x.Second.SellingPricePerKg && x.First.HistoricalAcquisitionCostPerKg == x.Second.HistoricalAcquisitionCostPerKg);
    private static string Cursor() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
    public static readonly Guid SettingsConflictId = Guid.Parse("00000000-0000-0000-0000-000000000099");
}
