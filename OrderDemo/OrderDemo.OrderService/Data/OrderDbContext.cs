using Microsoft.EntityFrameworkCore;
using OrderDemo.OrderService.Models;

namespace OrderDemo.OrderService.Data;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.HasKey(o => o.Id);
        order.Property(o => o.CustomerName).HasMaxLength(200).IsRequired();
        order.Property(o => o.Product).HasMaxLength(200).IsRequired();
        order.Property(o => o.UnitPrice).HasPrecision(18, 2);
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
    }
}
