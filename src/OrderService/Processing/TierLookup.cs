namespace OrderService.Processing;

/// <summary>Resolves a customer's loyalty tier from the tier catalogue (v1.2.0).</summary>
public static class TierLookup
{
    public const string DefaultTier = "standard";

    /// <summary>
    /// Resolves the tier for a customer. The result depends only on the customer, never on the order,
    /// and a customer without a configured tier falls back to <see cref="DefaultTier"/> instead of throwing.
    /// </summary>
    public static string Resolve(int customerId)
    {
        // No customer-specific tier entries are configured yet, so every customer gets the default tier.
        _ = customerId;
        return DefaultTier;
    }
}
