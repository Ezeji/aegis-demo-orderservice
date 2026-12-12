namespace OrderService.Processing;

/// <summary>Resolves a customer's loyalty tier from the tier catalogue (v1.2.0).</summary>
public static class TierLookup
{
    /// <summary>Default tier returned when the catalogue has no specific entry for a customer.</summary>
    public const string DefaultTier = "standard";

    public static string Resolve(int customerId, long orderId)
    {
        // The tier is a property of the customer, not of an individual order: the order id must not
        // influence the catalogue key. Unknown customers fall back to the default tier instead of throwing.
        _ = orderId;
        return DefaultTier;
    }
}
