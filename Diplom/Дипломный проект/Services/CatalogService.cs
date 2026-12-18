using System.Text.Json;
using CinemaAggregator.Data;
using CinemaAggregator.Dtos;
using CinemaAggregator.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace CinemaAggregator.Services;

public class CatalogService
{
    private readonly AppDbContext _db;
    private readonly IEnumerable<IContentProvider> _providers;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CatalogService> _logger;

    public CatalogService(AppDbContext db, IEnumerable<IContentProvider> providers,
        IDistributedCache cache, ILogger<CatalogService> logger)
    {
        _db = db; _providers = providers; _cache = cache; _logger = logger;
    }

    public async Task<List<ContentCardDto>> GetCatalogAsync(CatalogFilterRequest filter)
    {
        var cacheKey = $"catalog:{filter.GetHashCode()}";
        var cached = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cached))
            return JsonSerializer.Deserialize<List<ContentCardDto>>(cached) ?? new();

        var all = new List<ContentCardDto>();
        foreach (var provider in _providers)
        {
            try
            {
                var items = await provider.GetCatalogAsync(filter.Page, filter.PageSize);
                all.AddRange(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Provider {Platform} failed", provider.PlatformName);
            }
        }

        all = Deduplicate(all);
        all = ApplyFilters(all, filter);
        all = ApplySort(all, filter.SortBy);

        await _cache.SetStringAsync(cacheKey,
            JsonSerializer.Serialize(all),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });

        return all;
    }

    public async Task<List<ContentCardDto>> SearchAsync(string query, int page = 1, int limit = 20)
    {
        var cacheKey = $"search:{query.ToLower()}:{page}:{limit}";
        var cached = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cached))
            return JsonSerializer.Deserialize<List<ContentCardDto>>(cached) ?? new();

        var all = new List<ContentCardDto>();
        foreach (var provider in _providers)
        {
            try
            {
                var items = await provider.SearchAsync(query, page, limit);
                all.AddRange(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Provider {Platform} search failed", provider.PlatformName);
            }
        }

        all = Deduplicate(all);
        await _cache.SetStringAsync(cacheKey,
            JsonSerializer.Serialize(all),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });

        return all;
    }

    private static List<ContentCardDto> Deduplicate(List<ContentCardDto> items)
        => items.GroupBy(x => $"{x.Title.ToLower()}|{x.Year}|{x.Type}")
                .Select(g => g.First()).ToList();

    private static List<ContentCardDto> ApplyFilters(List<ContentCardDto> items, CatalogFilterRequest f)
    {
        if (!string.IsNullOrEmpty(f.Genre))
            items = items.Where(x => x.Genres.Any(g => g.Contains(f.Genre, StringComparison.OrdinalIgnoreCase))).ToList();
        if (f.YearFrom.HasValue) items = items.Where(x => x.Year >= f.YearFrom).ToList();
        if (f.YearTo.HasValue) items = items.Where(x => x.Year <= f.YearTo).ToList();
        if (!string.IsNullOrEmpty(f.Type)) items = items.Where(x => x.Type == f.Type).ToList();
        if (f.RatingMin.HasValue) items = items.Where(x => x.RatingKp >= f.RatingMin).ToList();
        if (f.SubscriptionOnly == true)
            items = items.Where(x => x.Availability.Any(a => a.AccessType == "subscription")).ToList();
        return items;
    }

    private static List<ContentCardDto> ApplySort(List<ContentCardDto> items, string? sortBy)
        => sortBy switch
        {
            "rating" => items.OrderByDescending(x => x.RatingKp).ToList(),
            "newest" => items.OrderByDescending(x => x.Year).ToList(),
            _ => items
        };
}