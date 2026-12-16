namespace CinemaAggregator.Dtos;

public record PlanResponse(
    Guid Id,
    string Name,
    decimal Price,
    int DurationDays,
    string? Description,
    List<string> CoveredPlatforms
);

public record SubscriptionCreateRequest(Guid PlanId);

public record SubscriptionResponse(
    Guid Id,
    Guid PlanId,
    string PlanName,
    string Status,
    DateTime? StartDate,
    DateTime? EndDate,
    bool AutoRenew,
    List<string> CoveredPlatforms,
    string? PaymentUrl = null
);

public record CreateSubscriptionResult(
    Guid SubscriptionId,
    string PaymentId,
    string ConfirmationUrl,
    string PlanName,
    decimal Amount
);

public record CancelResult(string Status, DateTime? AccessUntil);

public record PaymentStatusResult(string Status, Guid? SubscriptionId = null);