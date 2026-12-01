namespace OrderService.Data;

public sealed class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public static class OrderStatus
{
    public const string Pending = "Pending";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
}

public sealed class Order
{
    public long Id { get; set; }
    public int CustomerId { get; set; }

    /// <summary>Order total in cents. Money is stored as integer cents (SQLite cannot aggregate decimals server-side).</summary>
    public long TotalCents { get; set; }

    public long DiscountCents { get; set; }
    public string Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
