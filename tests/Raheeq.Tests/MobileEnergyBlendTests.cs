using System.Text.Json;
using Raheeq.Core;
using Raheeq.Mobile.Services;

namespace Raheeq.Tests;

public sealed class MobileEnergyBlendTests
{
    [Fact]
    public void OldSettingsPreserveExistingPricesAndDoNotInventBlendCost()
    {
        var settings = JsonSerializer.Deserialize<MobileBusinessSettings>(
            """{"MountainRetailPrice":131,"AcquisitionCostPerKg":21}""")!;
        Assert.Equal(131m, settings.MountainRetailPrice);
        Assert.Equal(21m, settings.AcquisitionCostPerKg);
        Assert.Equal(140m, settings.EnergyBlendRetailPrice);
        Assert.Null(settings.EnergyBlendAcquisitionCost);
    }

    [Theory]
    [InlineData(MobileBusinessSettings.PropolisName)]
    [InlineData(MobileBusinessSettings.BeePollenName)]
    public void AdditionalProductsAreDistinctWithoutInventedPricesOrCosts(string product)
    {
        var settings = new MobileBusinessSettings();
        Assert.Contains(product, MobileBusinessSettings.SpecialProducts);
        Assert.Equal(3, MobileBusinessSettings.SpecialProducts.Distinct().Count());
        Assert.Null(settings.SpecialRetailPriceFor(product));
        Assert.Null(settings.SpecialAcquisitionCostFor(product));
    }

    [Fact]
    public void AdditionalProductSettingsStaySeparateOnRoundTrip()
    {
        var settings = new MobileBusinessSettings
        {
            PropolisRetailPrice = 223m, PropolisAcquisitionCost = 81.25m,
            BeePollenRetailPrice = 123m, BeePollenAcquisitionCost = 41.75m
        };
        var restored = JsonSerializer.Deserialize<MobileBusinessSettings>(JsonSerializer.Serialize(settings))!;
        Assert.Equal(223m, restored.SpecialRetailPriceFor(MobileBusinessSettings.PropolisName));
        Assert.Equal(81.25m, restored.SpecialAcquisitionCostFor(MobileBusinessSettings.PropolisName));
        Assert.Equal(123m, restored.SpecialRetailPriceFor(MobileBusinessSettings.BeePollenName));
        Assert.Equal(41.75m, restored.SpecialAcquisitionCostFor(MobileBusinessSettings.BeePollenName));
        Assert.Equal(140m, restored.SpecialRetailPriceFor(MobileBusinessSettings.EnergyBlendName));
        Assert.Null(restored.SpecialAcquisitionCostFor(MobileBusinessSettings.EnergyBlendName));
    }

    [Fact]
    public void MobileSettingsRoundTripConfiguredBlendPriceAndCost()
    {
        var updated = new MobileBusinessSettings
        {
            EnergyBlendRetailPrice = 145m,
            EnergyBlendAcquisitionCost = 51.25m
        };
        var restored = JsonSerializer.Deserialize<MobileBusinessSettings>(JsonSerializer.Serialize(updated))!;
        Assert.Equal(145m, restored.EnergyBlendRetailPrice);
        Assert.Equal(51.25m, restored.EnergyBlendAcquisitionCost);
    }

    [Fact]
    public void OrderRoundTripKeepsDistinctHalfKiloLinesAndAgreedTotal()
    {
        var order = new Order
        {
            ActualDeliveryCost = 30m,
            DeliveryChargedToCustomer = 30m,
            Discount = 5m
        };
        order.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 0.5m, SellingPricePerKg = 130m, HistoricalAcquisitionCostPerKg = 20m });
        order.Lines.Add(new OrderLine { ProductName = MobileBusinessSettings.EnergyBlendName, QuantityKg = 0.5m, SellingPricePerKg = 140m, HistoricalAcquisitionCostPerKg = 51.25m });
        var encoded = CloudRowCodec.Make("order", order.Id, order);
        var restored = CloudRowCodec.Read<Order>(encoded);
        Assert.Equal(2, restored.Lines.Count);
        var blend = Assert.Single(restored.Lines, x => x.ProductName == MobileBusinessSettings.EnergyBlendName);
        Assert.Equal(0.5m, blend.QuantityKg);
        Assert.Equal("خلطة طاقة", blend.ProductName);
        Assert.Equal(51.25m, blend.HistoricalAcquisitionCostPerKg);
        Assert.Equal(160m, FinancialCalculator.CustomerTotal(restored));
    }
}
