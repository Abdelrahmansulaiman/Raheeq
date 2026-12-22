namespace Raheeq.Core;

public sealed record InventorySummary(decimal Total, decimal Reserved, decimal Available, decimal Sold, decimal Gifts);

public static class InventoryCalculator
{
    // Derive stock from current order state, rather than incrementing stock on every
    // return click or synchronization. Returned/cancelled orders no longer consume stock.
    // Legacy mobile lines have no product ID; use their saved product name.
    public static decimal CommittedQuantity(IEnumerable<Order> orders, string productName, Guid productId = default)
    {
        bool Matches(Guid id, string name) =>
            productId != Guid.Empty && id != Guid.Empty ? id == productId : name == productName;

        return orders.GroupBy(o => o.Id)
            .Select(g => g.OrderByDescending(o => o.Version).First())
            .Where(o => !o.IsDeleted && o.Status is
                OrderStatus.New or OrderStatus.Preparing or OrderStatus.Dispatched or OrderStatus.Delivered)
            .Sum(o => o.Lines.Where(l => Matches(l.ProductId, l.ProductName)).Sum(l => l.QuantityKg)
                    + o.Gifts.Where(l => Matches(l.ProductId, l.ProductName)).Sum(l => l.QuantityKg));
    }

    public static decimal AvailableFromPurchases(IEnumerable<Purchase> purchases, IEnumerable<Order> orders, string productName) =>
        purchases.Where(p => p.ProductName == productName && !p.IsDeleted).Sum(p => p.QuantityKg)
        - CommittedQuantity(orders, productName);

    public static decimal AvailableFromProduct(Product product, IEnumerable<Order> orders) =>
        product.InventoryKg - CommittedQuantity(orders, product.Name, product.Id);

    public static InventorySummary Summarize(IEnumerable<InventoryMovement> movements)
    {
        var rows = movements.ToList();
        var total = rows.Where(x => x.Type is InventoryMovementType.Opening or InventoryMovementType.Purchase or InventoryMovementType.Return or InventoryMovementType.Adjustment).Sum(x => x.QuantityKg)
                  - rows.Where(x => x.Type is InventoryMovementType.Sale or InventoryMovementType.Gift).Sum(x => x.QuantityKg);
        var reserved = rows.Where(x => x.Type == InventoryMovementType.Reserve).Sum(x => x.QuantityKg)
                     - rows.Where(x => x.Type == InventoryMovementType.ReleaseReservation).Sum(x => x.QuantityKg)
                     - rows.Where(x => x.Type == InventoryMovementType.Sale && x.OrderId != null).Sum(x => x.QuantityKg);
        reserved = Math.Max(0m, reserved);
        return new(total, reserved, total - reserved,
            rows.Where(x => x.Type == InventoryMovementType.Sale).Sum(x => x.QuantityKg),
            rows.Where(x => x.Type == InventoryMovementType.Gift).Sum(x => x.QuantityKg));
    }

    public static decimal WeightedAverageCost(decimal existingQty, decimal existingCost, decimal purchasedQty, decimal purchaseCost) =>
        existingQty + purchasedQty == 0m ? 0m : (existingQty * existingCost + purchasedQty * purchaseCost) / (existingQty + purchasedQty);
}
