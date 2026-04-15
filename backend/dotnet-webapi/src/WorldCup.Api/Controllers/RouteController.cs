using Microsoft.AspNetCore.Mvc;
using WorldCup.Api.Data;
using WorldCup.Api.Dtos;
using WorldCup.Api.Strategies;
using Microsoft.EntityFrameworkCore;
using WorldCup.Api.Utils;

namespace WorldCup.Api.Controllers;

/// <summary>
/// Route API — YOUR TASK #3 and #5
///
/// Implement route optimisation and budget calculation endpoints.
/// </summary>
[ApiController]
[Route("api/route")]
public class RouteController : ControllerBase
{
    private readonly WorldCupDbContext _context;
    private readonly IRouteStrategy _strategy;

    public RouteController(WorldCupDbContext context, IRouteStrategy strategy)
    {
        _context = context;
        _strategy = strategy;
    }

    // ============================================================
    //  POST /api/route/optimise — Optimise travel route for selected matches
    // ============================================================
    //
    // TODO: Implement this endpoint (YOUR TASK #3)
    //
    // Accept a list of match IDs and return an optimised travel route
    // using the injected IRouteStrategy.
    //
    // ============================================================
    [HttpPost("optimise")]
    public async Task<IActionResult> Optimise([FromBody] OptimiseRequestDto request)
    {
        // Validate request input
        if (request == null || request.MatchIds == null || request.MatchIds.Count == 0)
        {
            return BadRequest(new { error = "At least one match ID is required" });
        }

        // Fetch matches from database with related entities
        var matches = await _context.Matches
            .Include(m => m.City)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => request.MatchIds.Contains(m.Id))
            .ToListAsync();

        // Convert entities to DTOs for processing
        var matchDtos = matches
            .Select(MatchWithCityDto.FromEntity)
            .ToList();

        // Apply selected optimisation strategy
        var optimisedRoute = _strategy.Optimise(matchDtos);

        // Return optimised route
        return Ok(optimisedRoute);
    }

    // ==============================================================================
    //  POST /api/route/budget — Calculate trip costs and check budget (YOUR TASK #5)
    // ==============================================================================
    [HttpPost("budget")]
    public async Task<IActionResult> BudgetOptimise([FromBody] BudgetRequestDto request)
    {
        // Basic validation checks
        if (request == null || request.MatchIds == null || request.MatchIds.Count == 0)
        {
            return BadRequest(new { error = "At least one match ID is required" });
        }

        if (request.Budget <= 0)
        {
            return BadRequest(new { error = "Budget must be greater than 0" });
        }

        if (string.IsNullOrWhiteSpace(request.OriginCityId))
        {
            return BadRequest(new { error = "Origin city ID is required" });
        }

        // Fetch selected matches
        var matches = await _context.Matches
            .Include(m => m.City)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => request.MatchIds.Contains(m.Id))
            .ToListAsync();

        // Ensure matches exist
        if (matches.Count == 0)
        {
            return BadRequest(new { error = "No matches found for the supplied IDs" });
        }

        // Load all available flight prices
        var flightPrices = await _context.FlightPrices
            .Include(f => f.OriginCity)
            .Include(f => f.DestinationCity)
            .ToListAsync();

        // Convert matches to DTOs
        var matchDtos = matches
            .Select(MatchWithCityDto.FromEntity)
            .ToList();

        // CostCalculator uses a parameterless constructor
        var calculator = new CostCalculator();

        // Calculate expects parameters in this order:
        // matches, budget, originCityId, flightPrices
        var result = calculator.Calculate(
            matchDtos,
            request.Budget,
            request.OriginCityId,
            flightPrices);

        // Return cost breakdown and feasibility result
        return Ok(result);
    }

    // ============================================================================================
    //  POST /api/route/best-value — Find best match combination within budget (BONUS CHALLENGE #1)
    // ============================================================================================
    [HttpPost("best-value")]
    public async Task<IActionResult> BestValue([FromBody] BestValueRequestDto request)
    {
        // Validate request
        if (request == null)
        {
            return BadRequest(new { error = "Request is required" });
        }

        if (request.Budget <= 0)
        {
            return BadRequest(new { error = "Budget must be greater than 0" });
        }

        if (string.IsNullOrWhiteSpace(request.OriginCityId))
        {
            return BadRequest(new { error = "Origin city ID is required" });
        }

        // Load all matches (needed for optimisation selection)
        var matches = await _context.Matches
            .Include(m => m.City)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .ToListAsync();

        // Load flight pricing data
        var flightPrices = await _context.FlightPrices
            .Include(f => f.OriginCity)
            .Include(f => f.DestinationCity)
            .ToListAsync();

        // Convert to DTOs
        var matchDtos = matches
            .Select(MatchWithCityDto.FromEntity)
            .ToList();

        // Execute best value algorithm
        var finder = new WorldCup.Api.Bonus.BestValueFinder();
        var result = finder.FindBestValue(
            matchDtos,
            request.Budget,
            request.OriginCityId,
            flightPrices);

        // Return optimised selection
        return Ok(result);
    }
}