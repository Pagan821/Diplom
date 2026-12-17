namespace CinemaAggregator.Services;

public interface IEmailProvider
{
    Task SendCodeAsync(string email, string code);
}

public class MockEmailProvider : IEmailProvider
{
    private readonly ILogger<MockEmailProvider> _logger;
    public MockEmailProvider(ILogger<MockEmailProvider> logger) => _logger = logger;

    public Task SendCodeAsync(string email, string code)
    {
        _logger.LogInformation("=== Email to {Email}: код подтверждения {Code} ===", email, code);
        return Task.CompletedTask;
    }
}