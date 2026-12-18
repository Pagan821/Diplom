using CinemaAggregator.Dtos;

namespace CinemaAggregator.Services;

public interface IContentProvider
{
    string PlatformName { get; }
    Task<List<ContentCardDto>> SearchAsync(string query, int page = 1, int limit = 20);
    Task<List<ContentCardDto>> GetCatalogAsync(int page = 1, int limit = 20);
}