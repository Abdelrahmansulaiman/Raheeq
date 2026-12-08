using Microsoft.EntityFrameworkCore;
using Raheeq.Core;

namespace Raheeq.Infrastructure;

public sealed class SqliteBusinessStore(DbContextOptions<RaheeqDbContext> options) : IBusinessStore
{
    public Task<SyncResult> ImportSyncAsync(SyncBatch batch, CancellationToken ct = default) => new SyncImportService(options).ImportAsync(batch, ct);
    public async Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); return await db.Products.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct); }
    public async Task<IReadOnlyList<Order>> GetOrdersAsync(CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); return await db.Orders.AsNoTracking().Include(x => x.Lines).Include(x => x.Gifts).OrderByDescending(x => x.Date).ToListAsync(ct); }
    public async Task<IReadOnlyList<Expense>> GetExpensesAsync(CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); return await db.Expenses.AsNoTracking().Where(x => !x.IsDeleted).OrderByDescending(x => x.Date).ToListAsync(ct); }
    public async Task<BusinessSettings> GetSettingsAsync(CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); return await db.Settings.AsNoTracking().SingleAsync(x => x.Id == 1, ct); }
    public async Task AddOrderAsync(Order order, CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); db.Orders.Add(order); await db.SaveChangesAsync(ct); }
    public async Task UpdateOrderAsync(Guid id, OrderStatus status, PaymentStatus paymentStatus, decimal collected, CancellationToken ct = default)
    {
        await using var db = new RaheeqDbContext(options); var order = await db.Orders.SingleAsync(x => x.Id == id, ct);
        order.Status = status; order.PaymentStatus = paymentStatus; order.AmountCollected = collected;
        if (status == OrderStatus.Delivered && order.DeliveryDate is null) order.DeliveryDate = DateTimeOffset.Now;
        if (paymentStatus == PaymentStatus.Paid && order.PaymentDate is null) order.PaymentDate = DateTimeOffset.Now;
        order.Version++;
        await db.SaveChangesAsync(ct);
    }
    public async Task AddExpenseAsync(Expense expense, CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); db.Expenses.Add(expense); await db.SaveChangesAsync(ct); }
    public async Task SaveProductAsync(Product product, CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); product.Version++; product.UpdatedAt = DateTimeOffset.UtcNow; db.Products.Update(product); await db.SaveChangesAsync(ct); }
    public async Task SaveSettingsAsync(BusinessSettings settings, CancellationToken ct = default) { await using var db = new RaheeqDbContext(options); settings.Version++; settings.UpdatedAt = DateTimeOffset.UtcNow; db.Settings.Update(settings); await db.SaveChangesAsync(ct); }
    public Task<string> BackupAsync(CancellationToken ct = default) => DatabaseBootstrap.BackupAsync();
    public async Task AddPurchaseAsync(Purchase purchase, CancellationToken ct = default)
    {
        await using var db = new RaheeqDbContext(options); await using var tx = await db.Database.BeginTransactionAsync(ct);
        var product = await db.Products.SingleAsync(x => x.Id == purchase.ProductId, ct);
        product.AcquisitionCostPerKg = InventoryCalculator.WeightedAverageCost(product.InventoryKg, product.AcquisitionCostPerKg, purchase.QuantityKg, purchase.AcquisitionCostPerKg);
        product.InventoryKg += purchase.QuantityKg; db.Purchases.Add(purchase);
        db.InventoryMovements.Add(new InventoryMovement { ProductId = product.Id, PurchaseId = purchase.Id, Type = InventoryMovementType.Purchase, QuantityKg = purchase.QuantityKg, UnitCost = purchase.AcquisitionCostPerKg });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
}
