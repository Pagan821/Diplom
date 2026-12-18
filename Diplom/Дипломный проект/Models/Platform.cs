namespace CinemaAggregator.Models;

public class Platform
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? ApiUrl { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ContentAvailability> Availability { get; set; } = new List<ContentAvailability>();
}