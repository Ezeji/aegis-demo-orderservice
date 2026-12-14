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
            // Covering index: lifetime COUNT/SUM(TotalCents) per customer are answered from the index alone.
            o.HasIndex(x => new { x.CustomerId, x.Status, x.TotalCents });
            o.Property(x => x.Status).HasMaxLength(16);
        });
    }
}
