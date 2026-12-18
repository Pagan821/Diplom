namespace CinemaAggregator.Models;

public class Content
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ExternalId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? OriginalTitle { get; set; }
    public string? Description { get; set; }
    public int? Year { get; set; }
    public string Type { get; set; } = "film"; // film / series
    public double? RatingKp { get; set; }
    public double? RatingImdb { get; set; }
    public string? PosterUrl { get; set; }
    public string? TrailerUrl { get; set; }
    public int? AgeLimit { get; set; }
    public int? DurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ContentGenre> Genres { get; set; } = new List<ContentGenre>();
    public ICollection<ContentPerson> Persons { get; set; } = new List<ContentPerson>();
    public ICollection<ContentAvailability> Availability { get; set; } = new List<ContentAvailability>();
}