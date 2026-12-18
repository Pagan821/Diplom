namespace CinemaAggregator.Models;

public class ContentAvailability
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ContentId { get; set; }
    public Guid PlatformId { get; set; }
    public string AccessType { get; set; } = "subscription"; // subscription / rental / purchase
    public decimal? Price { get; set; }
    public string? Currency { get; set; }
    public string? Quality { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Content Content { get; set; } = null!;
    public Platform Platform { get; set; } = null!;
}