using WorldCup.Api.Dtos;
using WorldCup.Api.Models;

namespace WorldCup.Api.Bonus;

/// <summary>
/// BestValueFinder — BONUS CHALLENGE #1
///
/// ============================================================
/// WHAT YOU NEED TO IMPLEMENT:
/// ============================================================
///
/// Find the best combination of matches within a given budget.
///
/// Requirements:
/// - Maximize the number of matches that fit within budget
/// - Must include at least 1 match in each country (USA, Mexico, Canada)
/// - Minimum 5 matches required
/// - Return optimised route with cost breakdown
///
/// This is a combinatorial optimisation problem. You can use:
/// - Greedy approach: Start with cheapest matches, ensure country coverage
/// - Dynamic programming: Find optimal subset within budget
/// - Heuristic approach: Start with required countries, add cheapest remaining
///
/// ============================================================
/// HELPER METHODS PROVIDED:
/// ============================================================
///
/// Use the helper methods below in your implementation:
/// - GetMatchesByCountry(): Group matches by country
/// - GetFlightPrice(): Look up flight price between cities
/// - CalculateTripCost(): Calculate total cost for a set of matches
///
/// </summary>
public class BestValueFinder
{
    private static readonly List<string> RequiredCountries = new() { "USA", "Mexico", "Canada" };

    /// <summary>
    /// Find the best value combination of matches within budget.
    /// </summary>
    /// <param name="allMatches">All available matches</param>
    /// <param name="budget">Maximum budget in USD</param>
    /// <param name="originCityId">Starting city for the trip</param>
    /// <param name="flightPrices">Available flight prices</param>
    /// <returns>BestValueResultDto with the optimal match selection</returns>
    public BestValueResultDto FindBestValue(
        List<MatchWithCityDto> allMatches,
        double budget,
        string originCityId,
        List<FlightPrice> flightPrices)
    {
        // TODO: Implement best value finder (BONUS CHALLENGE #1)
        //
        // Suggested approach (greedy):
        // 1. First, ensure country coverage:
        //    - Pick the cheapest match from each required country
        //    - This guarantees we visit USA, Mexico, and Canada
        //
        // 2. Sort remaining matches by "value" (e.g., ticket price / quality)
        //
        // 3. Greedily add matches while staying within budget:
        //    - For each candidate match, calculate if adding it keeps us in budget
        //    - Consider both ticket price AND added flight/accommodation costs
        //
        // 4. Ensure minimum 5 matches:
        //    - If we can't reach 5 matches within budget, return WithinBudget = false
        //    - Set Message explaining the constraint
        //
        // 5. Build the optimised route using NearestNeighbour
        //
        // 6. Return BestValueResultDto with:
        //    - WithinBudget: true/false
        //    - Matches: selected matches
        //    - Route: optimised travel route
        //    - CostBreakdown: detailed costs
        //    - CountriesVisited: list of countries
        //    - MatchCount: number of matches
        //    - Message: description of result

        // Group matches upfront so country coverage can be enforced first
        var matchesByCountry = GetMatchesByCountry(allMatches);

        // Build an initial selection that covers all required countries
        var selectedMatches = new List<MatchWithCityDto>();

        foreach (var country in RequiredCountries)
        {
            // Fail early if a required country has no available matches
            if (!matchesByCountry.ContainsKey(country) || !matchesByCountry[country].Any())
            {
                return new BestValueResultDto
                {
                    WithinBudget = false,
                    Matches = new List<MatchWithCityDto>(),
                    CountriesVisited = new List<string>(),
                    MatchCount = 0,
                    Message = $"No matches available for required country: {country}"
                };
            }

            // Start with the cheapest option in each required country
            var cheapestMatch = matchesByCountry[country]
                .OrderBy(m => m.TicketPrice)
                .First();

            selectedMatches.Add(cheapestMatch);
        }

        // Remove duplicates in case the same match was added more than once
        selectedMatches = selectedMatches
            .GroupBy(m => m.Id)
            .Select(g => g.First())
            .ToList();

        // Remaining matches are considered in cheap-first order
        var remainingMatches = allMatches
            .Where(m => selectedMatches.All(s => s.Id != m.Id))
            .OrderBy(m => m.TicketPrice)
            .ThenBy(m => m.Kickoff)
            .ToList();

        // Greedily add matches while total trip cost stays within budget
        foreach (var match in remainingMatches)
        {
            var candidate = selectedMatches.Append(match).ToList();
            var cost = CalculateTripCost(candidate, originCityId, flightPrices);

            if (cost <= budget)
            {
                selectedMatches = candidate;
            }
        }

        // Sort final selection chronologically before building route/cost output
        selectedMatches = selectedMatches
            .OrderBy(m => m.Kickoff)
            .ToList();

        var totalCost = CalculateTripCost(selectedMatches, originCityId, flightPrices);

        var countriesVisited = selectedMatches
            .Select(m => m.City.Country)
            .Distinct()
            .ToList();

        var ticketCost = selectedMatches.Sum(m => m.TicketPrice);

        // Reuse sorted order for detailed flight and accommodation breakdown
        var sortedMatches = selectedMatches.OrderBy(m => m.Kickoff).ToList();
        var flightCost = 0.0;
        var accommodationCost = 0.0;

        if (sortedMatches.Any())
        {
            // Include the first leg from the origin city to the first match city
            flightCost += GetFlightPrice(originCityId, sortedMatches[0].City.Id, flightPrices);

            // Add travel between consecutive match cities
            for (int i = 1; i < sortedMatches.Count; i++)
            {
                flightCost += GetFlightPrice(
                    sortedMatches[i - 1].City.Id,
                    sortedMatches[i].City.Id,
                    flightPrices);
            }

            // Approximate accommodation by nights between matches
            for (int i = 0; i < sortedMatches.Count; i++)
            {
                var nights = 1;
                if (i < sortedMatches.Count - 1)
                {
                    var d1 = DateTime.Parse(sortedMatches[i].Kickoff.Split('T')[0]);
                    var d2 = DateTime.Parse(sortedMatches[i + 1].Kickoff.Split('T')[0]);
                    nights = Math.Max(1, (int)(d2 - d1).TotalDays);
                }

                accommodationCost += nights * sortedMatches[i].City.AccommodationPerNight;
            }
        }

        // Build a simple route representation from the selected matches
        var route = new OptimisedRouteDto
        {
            Stops = sortedMatches.Select((m, index) => new ItineraryStopDto
            {
                StopNumber = index + 1,
                City = m.City,
                Match = m,
                DistanceFromPrevious = 0
            }).ToList(),
            TotalDistance = 0,
            Strategy = "best-value"
        };

        // Return a helpful failure response if country coverage is met but minimum match count is not
        if (selectedMatches.Count < 5)
        {
            return new BestValueResultDto
            {
                WithinBudget = false,
                Matches = selectedMatches,
                Route = route,
                CostBreakdown = new CostBreakdownDto
                {
                    Tickets = ticketCost,
                    Flights = flightCost,
                    Accommodation = accommodationCost,
                    Total = totalCost
                },
                CountriesVisited = countriesVisited,
                MatchCount = selectedMatches.Count,
                Message = "Could not find at least 5 matches within budget while covering all countries."
            };
        }

        // Final response includes the selected matches, route, costs and feasibility flag
        return new BestValueResultDto
        {
            WithinBudget = totalCost <= budget,
            Matches = selectedMatches,
            Route = route,
            CostBreakdown = new CostBreakdownDto
            {
                Tickets = ticketCost,
                Flights = flightCost,
                Accommodation = accommodationCost,
                Total = totalCost
            },
            CountriesVisited = countriesVisited,
            MatchCount = selectedMatches.Count,
            Message = totalCost <= budget
                ? "Best value route found within budget."
                : "Route exceeds budget."
        };
    }

    // ============================================================
    // HELPER METHODS (Already implemented for you)
    // ============================================================

    /// <summary>
    /// Group matches by their country.
    /// </summary>
    protected Dictionary<string, List<MatchWithCityDto>> GetMatchesByCountry(List<MatchWithCityDto> matches)
    {
        return matches
            .GroupBy(m => m.City.Country)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>
    /// Look up the flight price between two cities.
    /// </summary>
    protected double GetFlightPrice(string fromCityId, string toCityId, List<FlightPrice> flightPrices)
    {
        if (fromCityId == toCityId) return 0;

        var price = flightPrices.FirstOrDefault(fp =>
            fp.OriginCityId == fromCityId && fp.DestinationCityId == toCityId);

        if (price != null) return price.PriceUsd;

        var avgPrice = flightPrices.Any() ? flightPrices.Average(fp => fp.PriceUsd) : 300;
        return avgPrice * 1.2;
    }

    /// <summary>
    /// Calculate the total cost for a set of matches.
    /// </summary>
    protected double CalculateTripCost(
        List<MatchWithCityDto> matches,
        string originCityId,
        List<FlightPrice> flightPrices)
    {
        if (!matches.Any()) return 0;

        var sortedMatches = matches.OrderBy(m => m.Kickoff).ToList();

        // Ticket costs
        var ticketCost = matches.Sum(m => m.TicketPrice);

        // Flight costs
        var flightCost = GetFlightPrice(originCityId, sortedMatches[0].City.Id, flightPrices);
        for (int i = 1; i < sortedMatches.Count; i++)
        {
            flightCost += GetFlightPrice(
                sortedMatches[i - 1].City.Id,
                sortedMatches[i].City.Id,
                flightPrices);
        }

        // Accommodation costs (simplified: assume 1 night per city change + nights between matches)
        var accommodationCost = 0.0;
        for (int i = 0; i < sortedMatches.Count; i++)
        {
            var nights = 1; // At least one night per match
            if (i < sortedMatches.Count - 1)
            {
                var d1 = DateTime.Parse(sortedMatches[i].Kickoff.Split('T')[0]);
                var d2 = DateTime.Parse(sortedMatches[i + 1].Kickoff.Split('T')[0]);
                nights = Math.Max(1, (int)(d2 - d1).TotalDays);
            }
            accommodationCost += nights * sortedMatches[i].City.AccommodationPerNight;
        }

        return ticketCost + flightCost + accommodationCost;
    }
}