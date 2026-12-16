namespace CinemaAggregator.Models;

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    /// <summary>pending / succeeded / cancelled / failed</summary>
    public string Status { get; set; } = "pending";
    public string? TransactionId { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    public UserSubscription Subscription { get; set; } = null!;
}