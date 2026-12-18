namespace CinemaAggregator.Models;

public class Genre
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;

    public ICollection<ContentGenre> Contents { get; set; } = new List<ContentGenre>();
}