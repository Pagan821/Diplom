namespace CinemaAggregator.Models;

public class LoginAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Identifier { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public int FailedCount { get; set; }
    public DateTime LastAttempt { get; set; } = DateTime.UtcNow;
}