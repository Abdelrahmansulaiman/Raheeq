using Microsoft.EntityFrameworkCore;
using Raheeq.Core;

namespace Raheeq.Infrastructure;

public sealed class RaheeqDbContext(DbContextOptions<RaheeqDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<GiftLine> GiftLines => Set<GiftLine>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<AdvertisingInsight> AdvertisingInsights => Set<AdvertisingInsight>();
    public DbSet<BusinessSettings> Settings => Set<BusinessSettings>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Order>().OwnsMany(x => x.Lines, b => { b.WithOwner().HasForeignKey("OrderId"); b.HasKey(x => x.Id); });
        model.Entity<Order>().OwnsMany(x => x.Gifts, b => { b.WithOwner().HasForeignKey("OrderId"); b.Property<Guid>("Id"); b.HasKey("Id"); });
        model.Entity<AdvertisingInsight>().HasIndex(x => new { x.EntityId, x.Level, x.ReportingDate }).IsUnique();
        model.Entity<Expense>().HasIndex(x => new { x.Source, x.ExternalId }).IsUnique();
        model.Entity<Purchase>().Ignore(x => x.TotalAmount);
        model.Entity<BusinessSettings>().HasData(new BusinessSettings());
        model.Entity<Product>().HasData(
            new Product { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), Name = "عسل جبلي", AcquisitionCostPerKg = 20m, RetailPricePerKg = 130m, WholesalePricePerKg = 55m },
            new Product { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), Name = "عسل زهور", AcquisitionCostPerKg = 20m, RetailPricePerKg = 100m, WholesalePricePerKg = 55m },
            new Product { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"), Name = "شهد عسل", AcquisitionCostPerKg = 20m },
            new Product { Id = Guid.Parse("00000000-0000-0000-0000-000000000004"), Name = "عسل بالمكسرات", AcquisitionCostPerKg = 20m });
    }
}
