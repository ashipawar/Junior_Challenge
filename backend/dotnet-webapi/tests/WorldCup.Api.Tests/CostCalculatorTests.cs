using WorldCup.Api.Dtos;
using WorldCup.Api.Models;
using WorldCup.Api.Utils;
using Xunit;

namespace WorldCup.Api.Tests;

/// <summary>
/// CostCalculatorTests
///
/// Validates cost calculation logic including:
/// - ticket, flight, and accommodation breakdown
/// - feasibility based on budget
/// - country coverage validation
/// </summary>
public class CostCalculatorTests
{
    private readonly CostCalculator _calculator;

    public CostCalculatorTests()
    {
        // CostCalculator uses a parameterless constructor
        _calculator = new CostCalculator();
    }

    [Fact]
    public void ShouldCalculateCostBreakdownAndReturnFeasibleWhenWithinBudgetAndAllCountriesVisited()
    {
        // Arrange: valid matches across all 3 required countries within budget
        var matches = new List<MatchWithCityDto>
        {
            new()
            {
                Id = "match-1",
                Kickoff = "2026-06-11T17:00:00Z",
                TicketPrice = 100,
                City = new City
                {
                    Id = "city-mexico-city",
                    Name = "Mexico City",
                    Country = "Mexico",
                    Latitude = 19.3029,
                    Longitude = -99.1505,
                    AccommodationPerNight = 110
                }
            },
            new()
            {
                Id = "match-2",
                Kickoff = "2026-06-12T19:00:00Z",
                TicketPrice = 150,
                City = new City
                {
                    Id = "city-new-york",
                    Name = "New York / New Jersey",
                    Country = "USA",
                    Latitude = 40.8128,
                    Longitude = -74.0742,
                    AccommodationPerNight = 300
                }
            },
            new()
            {
                Id = "match-3",
                Kickoff = "2026-06-14T20:00:00Z",
                TicketPrice = 200,
                City = new City
                {
                    Id = "city-toronto",
                    Name = "Toronto",
                    Country = "Canada",
                    Latitude = 43.6435,
                    Longitude = -79.3791,
                    AccommodationPerNight = 180
                }
            }
        };

        var flightPrices = new List<FlightPrice>
        {
            new() { Id = "flight-1", OriginCityId = "city-atlanta", DestinationCityId = "city-mexico-city", PriceUsd = 250 },
            new() { Id = "flight-2", OriginCityId = "city-mexico-city", DestinationCityId = "city-new-york", PriceUsd = 400 },
            new() { Id = "flight-3", OriginCityId = "city-new-york", DestinationCityId = "city-toronto", PriceUsd = 200 }
        };

        // Act: parameter order is matches, budget, originCityId, flightPrices
        var result = _calculator.Calculate(matches, 2500, "city-atlanta", flightPrices);

        // Assert: verify feasibility and cost breakdown
        Assert.True(result.Feasible);

        Assert.Equal(450, result.CostBreakdown.Tickets);
        Assert.Equal(850, result.CostBreakdown.Flights);
        Assert.Equal(710, result.CostBreakdown.Accommodation);
        Assert.Equal(2010, result.CostBreakdown.Total);

        Assert.Contains("Mexico", result.CountriesVisited);
        Assert.Contains("USA", result.CountriesVisited);
        Assert.Contains("Canada", result.CountriesVisited);
        Assert.Empty(result.MissingCountries);
    }

    [Fact]
    public void ShouldReturnNotFeasibleAndMinimumBudgetRequiredWhenOverBudget()
    {
        // Arrange: same trip, lower budget
        var matches = new List<MatchWithCityDto>
        {
            new()
            {
                Id = "match-1",
                Kickoff = "2026-06-11T17:00:00Z",
                TicketPrice = 100,
                City = new City { Id = "city-mexico-city", Country = "Mexico", AccommodationPerNight = 110 }
            },
            new()
            {
                Id = "match-2",
                Kickoff = "2026-06-12T19:00:00Z",
                TicketPrice = 150,
                City = new City { Id = "city-new-york", Country = "USA", AccommodationPerNight = 300 }
            },
            new()
            {
                Id = "match-3",
                Kickoff = "2026-06-14T20:00:00Z",
                TicketPrice = 200,
                City = new City { Id = "city-toronto", Country = "Canada", AccommodationPerNight = 180 }
            }
        };

        var flightPrices = new List<FlightPrice>
        {
            new() { OriginCityId = "city-atlanta", DestinationCityId = "city-mexico-city", PriceUsd = 250 },
            new() { OriginCityId = "city-mexico-city", DestinationCityId = "city-new-york", PriceUsd = 400 },
            new() { OriginCityId = "city-new-york", DestinationCityId = "city-toronto", PriceUsd = 200 }
        };

        // Act
        var result = _calculator.Calculate(matches, 1500, "city-atlanta", flightPrices);

        // Assert
        Assert.False(result.Feasible);
        Assert.Equal(2010, result.MinimumBudgetRequired);
        Assert.Contains("Increase your budget", result.Suggestions.First());
    }

    [Fact]
    public void ShouldReturnMissingCountriesWhenNotAllCountriesVisited()
    {
        // Arrange: Canada is missing
        var matches = new List<MatchWithCityDto>
        {
            new()
            {
                Kickoff = "2026-06-11T17:00:00Z",
                TicketPrice = 120,
                City = new City { Id = "mex", Country = "Mexico", AccommodationPerNight = 110 }
            },
            new()
            {
                Kickoff = "2026-06-12T19:00:00Z",
                TicketPrice = 175,
                City = new City { Id = "usa", Country = "USA", AccommodationPerNight = 300 }
            }
        };

        var flightPrices = new List<FlightPrice>();

        // Act
        var result = _calculator.Calculate(matches, 5000, "origin", flightPrices);

        // Assert
        Assert.False(result.Feasible);
        Assert.Contains("Canada", result.MissingCountries);
        Assert.Contains("Add at least one match", result.Suggestions.First());
    }
}