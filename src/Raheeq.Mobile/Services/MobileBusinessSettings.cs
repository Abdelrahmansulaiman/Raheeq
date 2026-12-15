namespace Raheeq.Mobile.Services;

public sealed class MobileBusinessSettings
{
    public string Id { get; set; } = "business";
    public decimal MountainRetailPrice { get; set; } = 130m;
    public decimal MountainWholesalePrice { get; set; } = 55m;
    public decimal WildflowerRetailPrice { get; set; } = 100m;
    public decimal WildflowerWholesalePrice { get; set; } = 55m;
    public const string EnergyBlendName = "خلطة طاقة";
    public const string PropolisName = "عكبر";
    public const string BeePollenName = "حبوب لقاح";
    public static IReadOnlyList<string> SpecialProducts { get; } = Array.AsReadOnly(new[] { EnergyBlendName, PropolisName, BeePollenName });
    public static bool IsSpecialProduct(string product) => product is EnergyBlendName or PropolisName or BeePollenName;
    public decimal EnergyBlendRetailPrice { get; set; } = 140m;
    public decimal? EnergyBlendAcquisitionCost { get; set; }
    public decimal? PropolisRetailPrice { get; set; }
    public decimal? PropolisAcquisitionCost { get; set; }
    public decimal? BeePollenRetailPrice { get; set; }
    public decimal? BeePollenAcquisitionCost { get; set; }

    public decimal? SpecialRetailPriceFor(string product) => product switch
    {
        EnergyBlendName => EnergyBlendRetailPrice, PropolisName => PropolisRetailPrice,
        BeePollenName => BeePollenRetailPrice, _ => null
    };

    public decimal? SpecialAcquisitionCostFor(string product) => product switch
    {
        EnergyBlendName => EnergyBlendAcquisitionCost, PropolisName => PropolisAcquisitionCost,
        BeePollenName => BeePollenAcquisitionCost, _ => null
    };
    public decimal AcquisitionCostPerKg { get; set; } = 20m;
    public decimal WestBankDelivery { get; set; } = 20m;
    public decimal JerusalemDelivery { get; set; } = 30m;
    public decimal InsideDelivery { get; set; } = 70m;
    public decimal DailyAdvertisingBudget { get; set; } = 50m;
    public decimal MonthlyProfitTarget { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.Now;
    public long Version { get; set; } = 1;
}
