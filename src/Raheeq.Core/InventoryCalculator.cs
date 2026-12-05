namespace Raheeq.Core;

public sealed record InventorySummary(decimal Total, decimal Reserved, decimal Available, decimal Sold, decimal Gifts);

public static class InventoryCalculator
{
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
