namespace OrderService.Processing;

/// <summary>Resolves a customer's loyalty tier from the tier catalogue (v1.2.0).</summary>
public static class TierLookup
{
    public static string Resolve(int customerId, long orderId)
    {
        // Bug: the catalogue key is built from the order id instead of the customer id, so every
        // fifth order looks up a tier that does not exist.
        var key = orderId % 5;
        return key == 0
            ? throw new InvalidOperationException($"No loyalty tier configured for key {key} (customer {customerId}).")
            : "standard";
    }
}
