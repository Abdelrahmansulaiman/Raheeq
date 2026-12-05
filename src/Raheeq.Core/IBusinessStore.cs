namespace Raheeq.Core;

public interface IBusinessStore
{
    Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetOrdersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Expense>> GetExpensesAsync(CancellationToken cancellationToken = default);
    Task<BusinessSettings> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task AddOrderAsync(Order order, CancellationToken cancellationToken = default);
    Task UpdateOrderAsync(Guid orderId, OrderStatus status, PaymentStatus paymentStatus, decimal amountCollected, CancellationToken cancellationToken = default);
    Task AddExpenseAsync(Expense expense, CancellationToken cancellationToken = default);
    Task AddPurchaseAsync(Purchase purchase, CancellationToken cancellationToken = default);
    Task SaveProductAsync(Product product, CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(BusinessSettings settings, CancellationToken cancellationToken = default);
    Task<string> BackupAsync(CancellationToken cancellationToken = default);
    Task<SyncResult> ImportSyncAsync(SyncBatch batch, CancellationToken cancellationToken = default);
}
