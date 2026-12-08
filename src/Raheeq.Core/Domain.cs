namespace Raheeq.Core;

public enum SaleType { Retail, Wholesale }
public enum OrderStatus { New, Preparing, Dispatched, Delivered, Cancelled, Returned }
public enum PaymentStatus { Unpaid, PartiallyPaid, Paid }
public enum DeliveryPaymentResponsibility { Customer, Business, Shared, Pickup }

public sealed class Product
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public decimal AcquisitionCostPerKg { get; set; }
    public decimal RetailPricePerKg { get; set; }
    public decimal WholesalePricePerKg { get; set; }
    public decimal InventoryKg { get; set; }
    public bool IsActive { get; set; } = true;
    public long Version { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
}

public enum InventoryMovementType { Opening, Purchase, Reserve, ReleaseReservation, Sale, Gift, Return, Adjustment }

public sealed class Purchase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public Guid ProductId { get; set; }
    public decimal QuantityKg { get; set; }
    public decimal AcquisitionCostPerKg { get; set; }
    public decimal TotalAmount => QuantityKg * AcquisitionCostPerKg;
    public decimal AmountPaid { get; set; }
    public string ProductName { get; set; } = "عسل جبلي";
    public string? Notes { get; set; }
    public long Version { get; set; } = 1;
    public bool IsDeleted { get; set; }
}

public sealed class InventoryMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Guid? OrderId { get; set; }
    public Guid? PurchaseId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public InventoryMovementType Type { get; set; }
    public decimal QuantityKg { get; set; }
    public decimal UnitCost { get; set; }
    public string? Reason { get; set; }
}

public sealed class Expense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Category { get; set; } = "أخرى";
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
    public string Source { get; set; } = "Manual";
    public string? ExternalId { get; set; }
    public long Version { get; set; } = 1;
    public bool IsDeleted { get; set; }
}

public sealed class AdvertisingInsight
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string EntityId { get; set; }
    public string Level { get; set; } = "ad";
    public required string Name { get; set; }
    public DateOnly ReportingDate { get; set; }
    public decimal Spend { get; set; }
    public long? Impressions { get; set; }
    public long? Reach { get; set; }
    public decimal? Conversations { get; set; }
    public decimal? DailyBudget { get; set; }
}

public sealed class BusinessSettings
{
    public int Id { get; set; } = 1;
    public string BusinessName { get; set; } = "رحيق";
    public string Currency { get; set; } = "ILS";
    public string TimeZone { get; set; } = "Asia/Hebron";
    public decimal DefaultAcquisitionCost { get; set; } = 20m;
    public decimal DailyAdvertisingBudget { get; set; } = 50m;
    public decimal PackagingCost { get; set; }
    public long Version { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class OrderLine
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public decimal QuantityKg { get; init; }
    public decimal SellingPricePerKg { get; init; }
    public decimal HistoricalAcquisitionCostPerKg { get; init; }
    public decimal Revenue => QuantityKg * SellingPricePerKg;
    public decimal Cost => QuantityKg * HistoricalAcquisitionCostPerKg;
}

public sealed class GiftLine
{
    public Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public decimal QuantityKg { get; init; }
    public decimal HistoricalCostPerKg { get; init; }
    public decimal Cost => QuantityKg * HistoricalCostPerKg;
}

public sealed class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string OrderNumber { get; set; } = $"RH-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset? DeliveryDate { get; set; }
    public DateTimeOffset? PaymentDate { get; set; }
    public string? CustomerName { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Region { get; set; }
    public string? AdvertisingSource { get; set; }
    public SaleType SaleType { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public List<OrderLine> Lines { get; set; } = [];
    public List<GiftLine> Gifts { get; set; } = [];
    public decimal Discount { get; set; }
    public decimal ActualDeliveryCost { get; set; }
    public decimal DeliveryChargedToCustomer { get; set; }
    public DeliveryPaymentResponsibility DeliveryResponsibility { get; set; } = DeliveryPaymentResponsibility.Customer;
    public decimal OtherDirectExpenses { get; set; }
    public decimal AmountCollected { get; set; }
    public string? Notes { get; set; }
    public long Version { get; set; } = 1;
    public bool IsDeleted { get; set; }
}

public sealed record SyncBatch(IReadOnlyList<Order> Orders, IReadOnlyList<Expense> Expenses, IReadOnlyList<Purchase> Purchases);
public sealed record SyncResult(IReadOnlyList<Guid> Acknowledged, IReadOnlyList<Guid> Conflicts);

public sealed record SyncPayload(
    IReadOnlyList<Order> Orders,
    IReadOnlyList<Expense> Expenses,
    IReadOnlyList<Purchase> Purchases,
    IReadOnlyList<Product> Products,
    BusinessSettings? Settings,
    string? Cursor = null);

public sealed record SyncPushRequest(int Protocol, string DeviceId, string RequestId, SyncPayload Payload);
public sealed record SyncPushResponse(IReadOnlyList<Guid> Acknowledged, IReadOnlyList<Guid> Conflicts, string Cursor);
public sealed record SyncPullRequest(int Protocol, string DeviceId, string RequestId, string? Cursor);
public sealed record SyncPullResponse(SyncPayload Payload, string Cursor);
public sealed record PairRequest(int Protocol, string DeviceId, string DeviceName, string Token);
public sealed record PairResponse(string DeviceId, string AccessToken, string ServerName, int Protocol);
public sealed record MobileConnectionSetup(string Address, string Token, DateTimeOffset ExpiresAt, string RootCertificatePath, string RootThumbprint, string QrDataUri);

public interface IMobileConnectionService
{
    string? Address { get; }
    string? RootCertificatePath { get; }
    string? RootThumbprint { get; }
    IReadOnlyList<string> PairedDevices { get; }
    MobileConnectionSetup CreatePairingSetup();
    void Revoke(string deviceId);
}

public sealed record OrderFinancials(
    decimal ProductRevenue,
    decimal ProductCost,
    decimal GiftCost,
    decimal NetDeliveryCost,
    decimal Contribution);

public sealed record PeriodFinancials(
    decimal ConfirmedSales,
    decimal DeliveredSales,
    decimal CollectedCash,
    decimal ExpectedProfit,
    decimal ActualProfit);
