using CinemaAggregator.Dtos;

namespace CinemaAggregator.Services;

public class WinkAdapter : IContentProvider
{
    private readonly ILogger<WinkAdapter> _logger;
    public string PlatformName => "Wink";

    public WinkAdapter(ILogger<WinkAdapter> logger) => _logger = logger;

    public Task<List<ContentCardDto>> SearchAsync(string query, int page = 1, int limit = 20)
    {
        _logger.LogInformation("Wink search (mock) for {Query}", query);
        var list = new List<ContentCardDto>
        {
            new(Guid.NewGuid(), "wink-1", "Матрица", "The Matrix", "Классика sci-fi", 1999, "film",
                8.5, 8.7, "https://example.com/poster1.jpg", 16, new List<string> { "фантастика", "боевик" },
                new List<AvailabilityDto> { new("Wink", "subscription", null, null, "HD") })
        };
        return Task.FromResult(list);
    }

    public Task<List<ContentCardDto>> GetCatalogAsync(int page = 1, int limit = 20)
        => SearchAsync("", page, limit);
}