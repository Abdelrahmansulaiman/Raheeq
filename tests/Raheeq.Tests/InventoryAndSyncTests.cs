using Raheeq.Core;
using Raheeq.Infrastructure;
using System.Security.Cryptography;

namespace Raheeq.Tests;

public sealed class InventoryAndSyncTests
{
    [Fact]
    public void DeliveryDoesNotDoubleDeductReservation()
    {
        var order = Guid.NewGuid();
        var result = InventoryCalculator.Summarize([
            new() { Type = InventoryMovementType.Opening, QuantityKg = 10m },
            new() { Type = InventoryMovementType.Reserve, QuantityKg = 2m, OrderId = order },
            new() { Type = InventoryMovementType.Sale, QuantityKg = 2m, OrderId = order }
        ]);
        Assert.Equal(8m, result.Total); Assert.Equal(0m, result.Reserved); Assert.Equal(8m, result.Available);
    }

    [Fact]
    public void ReturnedOrderRestoresEachProductExactlyOnce()
    {
        var mountain = new Product { Name = "عسل جبلي", InventoryKg = 10m };
        var flower = new Product { Name = "عسل زهور", InventoryKg = 4m };
        Purchase[] purchases = [
            new() { ProductName = mountain.Name, QuantityKg = 10m },
            new() { ProductName = flower.Name, QuantityKg = 4m },
            new() { ProductName = flower.Name, QuantityKg = 99m, IsDeleted = true }
        ];
        var order = new Order { Status = OrderStatus.Dispatched, Lines = [
            new() { ProductId = mountain.Id, ProductName = mountain.Name, QuantityKg = 2m },
            new() { ProductName = flower.Name, QuantityKg = 0.5m }
        ], Gifts = [
            new() { ProductId = flower.Id, ProductName = flower.Name, QuantityKg = 0.25m }
        ] };
        var other = new Order { Status = OrderStatus.Delivered, Lines = [
            new() { ProductName = mountain.Name, QuantityKg = 1m }
        ] };
        var older = new Order { Id = order.Id, Version = 1, Status = OrderStatus.Dispatched, Lines = order.Lines, Gifts = order.Gifts };
        Order[] orders = [order, other];
        void AssertStocks(decimal mountainKg, decimal flowerKg, Order[] snapshot)
        {
            Assert.Equal(mountainKg, InventoryCalculator.AvailableFromPurchases(purchases, snapshot, mountain.Name));
            Assert.Equal(flowerKg, InventoryCalculator.AvailableFromPurchases(purchases, snapshot, flower.Name));
            Assert.Equal(mountainKg, InventoryCalculator.AvailableFromProduct(mountain, snapshot));
            Assert.Equal(flowerKg, InventoryCalculator.AvailableFromProduct(flower, snapshot));
        }

        AssertStocks(7m, 3.25m, orders);
        order.Status = OrderStatus.Delivered;
        AssertStocks(7m, 3.25m, orders);
        order.Status = OrderStatus.Returned;
        order.Version++;
        AssertStocks(9m, 4m, orders);
        AssertStocks(9m, 4m, [order, order, older, other]); // same return and stale sync cannot double restore
        AssertStocks(9m, 4m, [older, order, other]);
        Assert.Equal(10m, mountain.InventoryKg); // no product writes/migration required
        Assert.Equal(4m, flower.InventoryKg);

        order.Status = OrderStatus.Dispatched;
        order.Version++;
        AssertStocks(7m, 3.25m, orders); // explicit reopen consumes exactly once
        order.Status = OrderStatus.Cancelled;
        AssertStocks(9m, 4m, orders);
        order.Status = OrderStatus.New;
        order.IsDeleted = true;
        AssertStocks(9m, 4m, orders);
    }

    [Fact]
    public void WeightedAverageCostIsDocumentedFormula() => Assert.Equal(24m, InventoryCalculator.WeightedAverageCost(10m, 20m, 5m, 32m));

    [Fact]
    public void EncryptedSyncRoundTripAndWrongPasswordFails()
    {
        var encrypted = EncryptedSyncFile.Encrypt(new[] { "record-1" }, "strong-password");
        Assert.DoesNotContain("record-1", Convert.ToBase64String(encrypted));
        Assert.Equal("record-1", EncryptedSyncFile.Decrypt<string[]>(encrypted, "strong-password")[0]);
        Assert.ThrowsAny<CryptographicException>(() => EncryptedSyncFile.Decrypt<string[]>(encrypted, "wrong"));
    }
}
