using CinemaAggregator.Dtos;
using CinemaAggregator.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaAggregator.Controllers;

[ApiController]
[Route("api/v1/catalog")]
[Produces("application/json")]
public class CatalogController : ControllerBase
{
    private readonly CatalogService _catalog;
    public CatalogController(CatalogService catalog) => _catalog = catalog;

    [HttpGet]
    public async Task<IActionResult> GetCatalog([FromQuery] CatalogFilterRequest filter)
    {
        var items = await _catalog.GetCatalogAsync(filter);
        return Ok(new { total = items.Count, items });
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(q)) return BadRequest(new { error = "Query is required" });
        var items = await _catalog.SearchAsync(q, page, limit);
        return Ok(new { total = items.Count, items });
    }
}