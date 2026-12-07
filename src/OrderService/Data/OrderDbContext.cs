using Microsoft.EntityFrameworkCore;

namespace OrderService.Data;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().ToTable("Customers");
        modelBuilder.Entity<Order>(o =>
        {
            o.ToTable("Orders");
            o.HasIndex(x => new { x.CustomerId, x.Status });
            o.Property(x => x.Status).HasMaxLength(16);
        });
    }
}
