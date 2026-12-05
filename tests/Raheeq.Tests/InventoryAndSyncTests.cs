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
