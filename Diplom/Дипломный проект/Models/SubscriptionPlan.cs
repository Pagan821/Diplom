namespace CinemaAggregator.Models;

public class SubscriptionPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;        // "Базовая", "Стандарт", "Премиум"
    public decimal Price { get; set; }
    public int DurationDays { get; set; }                   // 30, 90, 365
    public string? Description { get; set; }
    /// <summary>JSON-массив сервисов: ["Кинопоиск","IVI","Okko"]</summary>
    public string CoveredPlatformsJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;

    public ICollection<UserSubscription> Subscriptions { get; set; } = new List<UserSubscription>();
}