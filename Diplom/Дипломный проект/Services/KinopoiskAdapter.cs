using System.Text.Json;
using CinemaAggregator.Dtos;

namespace CinemaAggregator.Services;

public class KinopoiskAdapter : IContentProvider
{
    private readonly HttpClient _http;
    private readonly ILogger<KinopoiskAdapter> _logger;

    public string PlatformName => "Кинопоиск";

    public KinopoiskAdapter(IHttpClientFactory factory, IConfiguration config, ILogger<KinopoiskAdapter> logger)
    {
        _logger = logger;
        _http = factory.CreateClient("Kinopoisk");
        _http.BaseAddress = new Uri(config["ExternalApis:Kinopoisk:BaseUrl"]!);
        _http.DefaultRequestHeaders.Add("X-API-KEY", config["ExternalApis:Kinopoisk:ApiKey"]);
    }

    public async Task<List<ContentCardDto>> SearchAsync(string query, int page = 1, int limit = 20)
    {
        try
        {
            var url = $"movie/search?query={Uri.EscapeDataString(query)}&page={page}&limit={limit}";
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Kinopoisk search returned {StatusCode}", response.StatusCode);
                return new();
            }
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            return ParseMovies(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kinopoisk search failed");
            return new();
        }
    }

    public async Task<List<ContentCardDto>> GetCatalogAsync(int page = 1, int limit = 20)
    {
        try
        {
            var url = $"movie?page={page}&limit={limit}&sortField=rating.kp&sortType=DESC";
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return new();
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            return ParseMovies(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kinopoisk catalog failed");
            return new();
        }
    }

    private List<ContentCardDto> ParseMovies(JsonElement json)
    {
        var result = new List<ContentCardDto>();
        if (!json.TryGetProperty("docs", out var docs)) return result;

        foreach (var doc in docs.EnumerateArray())
        {
            var id = doc.TryGetProperty("id", out var idProp) ? idProp.GetInt32().ToString() : "";
            var title = doc.TryGetProperty("name", out var nameProp) ? nameProp.GetString() ?? "" : "";
            var year = doc.TryGetProperty("year", out var yearProp) && yearProp.ValueKind == JsonValueKind.Number
                ? yearProp.GetInt32() : (int?)null;
            var type = doc.TryGetProperty("type", out var typeProp) ? typeProp.GetString() ?? "film" : "film";
            var ratingKp = doc.TryGetProperty("rating", out var ratingProp) && ratingProp.TryGetProperty("kp", out var kpProp)
                ? kpProp.GetDouble() : (double?)null;
            var posterUrl = doc.TryGetProperty("poster", out var posterProp) && posterProp.TryGetProperty("url", out var urlProp)
                ? urlProp.GetString() : null;

            var genres = new List<string>();
            if (doc.TryGetProperty("genres", out var genresProp))
                foreach (var g in genresProp.EnumerateArray())
                    if (g.TryGetProperty("name", out var gn)) genres.Add(gn.GetString() ?? "");

            result.Add(new ContentCardDto(
                Guid.NewGuid(), id, title, null, null, year, type, ratingKp, null,
                posterUrl, null, genres,
                new List<AvailabilityDto> { new("Кинопоиск", "subscription", null, null, null) }
            ));
        }
        return result;
    }
}