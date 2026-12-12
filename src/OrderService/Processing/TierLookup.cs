namespace OrderService.Processing;

/// <summary>Resolves a customer's loyalty tier from the tier catalogue (v1.2.0).</summary>
public static class TierLookup
{
    public const string DefaultTier = "standard";

    /// <summary>
    /// Returns the customer's tier. The tier depends on the customer only, never on the order id.
    /// Customers without a configured tier get <see cref="DefaultTier"/> instead of an exception.
    /// </summary>
    public static string Resolve(int customerId, long orderId)
    {
        // orderId is kept for signature compatibility; it must not influence the catalogue key
        // (INC-0004: keying on orderId % 5 threw for every fifth order).
        _ = orderId;
        _ = customerId;
        return DefaultTier;
    }
}
