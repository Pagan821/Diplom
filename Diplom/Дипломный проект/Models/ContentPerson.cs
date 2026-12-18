namespace CinemaAggregator.Models;

public class ContentPerson
{
    public Guid ContentId { get; set; }
    public Guid PersonId { get; set; }
    public string Role { get; set; } = "actor"; // actor / director

    public Content Content { get; set; } = null!;
    public Person Person { get; set; } = null!;
}