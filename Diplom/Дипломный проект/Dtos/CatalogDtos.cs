namespace CinemaAggregator.Dtos;

public record ContentCardDto(
    Guid Id,
    string ExternalId,
    string Title,
    string? OriginalTitle,
    string? Description,
    int? Year,
    string Type,
    double? RatingKp,
    double? RatingImdb,
    string? PosterUrl,
    int? AgeLimit,
    List<string> Genres,
    List<AvailabilityDto> Availability
);

public record AvailabilityDto(
    string Platform,
    string AccessType,
    decimal? Price,
    string? Currency,
    string? Quality
);

public record CatalogFilterRequest(
    string? Genre = null,
    int? YearFrom = null,
    int? YearTo = null,
    string? Type = null,
    string? Source = null,
    double? RatingMin = null,
    bool? SubscriptionOnly = null,
    string? SortBy = "relevance",
    int Page = 1,
    int PageSize = 20
);