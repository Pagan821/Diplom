namespace CinemaAggregator.Models;

public class Person
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }

    public ICollection<ContentPerson> Contents { get; set; } = new List<ContentPerson>();
}