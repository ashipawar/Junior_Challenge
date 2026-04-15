using Microsoft.AspNetCore.Mvc;
using WorldCup.Api.Data;
using Microsoft.EntityFrameworkCore;
using WorldCup.Api.Dtos;

namespace WorldCup.Api.Controllers;

/// <summary>
/// Matches API — YOUR TASK #2
///
/// Implement the REST endpoints for matches.
/// </summary>
[ApiController]
[Route("api/matches")]
public class MatchesController : ControllerBase
{
    private readonly WorldCupDbContext _context;

    public MatchesController(WorldCupDbContext context)
    {
        _context = context;
    }

    // ============================================================
    //  GET /api/matches — Return all matches (with optional filters)
    // ============================================================
    //
    // TODO: Implement this endpoint (YOUR TASK #2)
    //
    // Return all matches with their related city, home team, and away team
    // data included (not just foreign key IDs).
    //
    // Query parameters (both optional):
    //   ?city=city-atlanta   — filter matches by city ID
    //   ?date=2026-06-11     — filter matches by kickoff date
    //
    // Hints:
    //   - Use _context.Matches
    //         .Include(m => m.HomeTeam)
    //         .Include(m => m.AwayTeam)
    //         .Include(m => m.City)
    //     to eagerly load related data.
    //
    //   - Apply .Where() filters conditionally based on query params.
    //     For date filtering, match.Kickoff.StartsWith(date) works
    //     since kickoff is stored as an ISO string (e.g. "2026-06-11T17:00:00Z").
    //
    //   - Map each Match entity to a MatchWithCityDto using
    //     MatchWithCityDto.FromEntity(match) before returning.
    //
    // Expected response: [{ id, homeTeam, awayTeam, city, kickoff, group, matchDay }, ...]
    //
    // ============================================================
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? city, [FromQuery] string? date)
    {
        // Build base query including related entities
        var query = _context.Matches
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.City)
            .AsQueryable();

        // Apply city filter
        if (!string.IsNullOrWhiteSpace(city))
        {
            // Normalize input for case-insensitive comparison
            var cityFilter = city.Trim().ToLower();

            // Filter by either CityId or City Name
            query = query.Where(m =>
                m.CityId.ToLower() == cityFilter ||
                m.City.Name.ToLower() == cityFilter);
        }

        // Apply date filter
        if (!string.IsNullOrWhiteSpace(date))
        {
            var dateFilter = date.Trim();

            // Match ISO string prefix (YYYY-MM-DD)
            query = query.Where(m => m.Kickoff.StartsWith(dateFilter));
        }

        // Execute query and fetch results from database
        var matches = await query.ToListAsync();

        // Map entities to DTOs for clean API response
        var result = matches.Select(MatchWithCityDto.FromEntity);
        return Ok(result);
    }

    // ============================================================
    //  GET /api/matches/{id} — Return a single match by ID
    // ============================================================
    //
    // TODO: Implement this endpoint (YOUR TASK #2)
    //
    // Look up a single match by its ID and return it with related data.
    //
    // Hints:
    //   - Use .Include() for HomeTeam, AwayTeam, and City (same as above).
    //   - Use .FirstOrDefaultAsync(m => m.Id == id) to find the match.
    //   - Return 404 if the match is not found.
    //   - Map to MatchWithCityDto before returning.
    //
    // Expected response: { id, homeTeam, awayTeam, city, kickoff, group, matchDay }
    //
    // ============================================================
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        // Fetch match with related data
        var match = await _context.Matches
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.City)
            .FirstOrDefaultAsync(m => m.Id == id);

        // Handle case where match does not exist
        if (match == null)
        {
            return NotFound(new { error = "Match not found" });
        }

        return Ok(MatchWithCityDto.FromEntity(match));
    }
}