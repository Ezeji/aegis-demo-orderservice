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
            // Covering index for the loyalty aggregate (COUNT/SUM of TotalCents per customer+status).
            o.HasIndex(x => new { x.CustomerId, x.Status, x.TotalCents });
            o.Property(x => x.Status).HasMaxLength(16);
        });
    }
}
