namespace CinemaAggregator.Services;

public interface ISmsProvider
{
    Task SendCodeAsync(string phone, string code);
}

public class MockSmsProvider : ISmsProvider
{
    private readonly ILogger<MockSmsProvider> _logger;
    public MockSmsProvider(ILogger<MockSmsProvider> logger) => _logger = logger;

    public Task SendCodeAsync(string phone, string code)
    {
        _logger.LogInformation("=== SMS to {Phone}: код подтверждения {Code} ===", phone, code);
        return Task.CompletedTask;
    }
}