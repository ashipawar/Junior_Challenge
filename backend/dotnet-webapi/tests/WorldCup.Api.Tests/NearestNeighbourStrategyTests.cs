using WorldCup.Api.Dtos;
using WorldCup.Api.Models;
using WorldCup.Api.Strategies;
using Xunit;

namespace WorldCup.Api.Tests;

/// <summary>
/// NearestNeighbourStrategyTests
///
/// Verifies that the nearest-neighbour route strategy handles
/// normal, empty, and same-day selection scenarios correctly.
/// </summary>
public class NearestNeighbourStrategyTests
{
    private readonly NearestNeighbourStrategy _strategy;

    public NearestNeighbourStrategyTests()
    {
        _strategy = new NearestNeighbourStrategy();
    }

    [Fact]
    public void ShouldReturnValidRouteForMultipleMatches()
    {
        // Arrange: create matches across multiple dates and cities
        var matches = new List<MatchWithCityDto>
        {
            new()
            {
                Kickoff = "2026-06-10T15:00:00",
                City = new City
                {
                    Name = "London",
                    Latitude = 51.5074,
                    Longitude = -0.1278
                }
            },
            new()
            {
                Kickoff = "2026-06-11T18:00:00",
                City = new City
                {
                    Name = "Paris",
                    Latitude = 48.8566,
                    Longitude = 2.3522
                }
            },
            new()
            {
                Kickoff = "2026-06-12T20:00:00",
                City = new City
                {
                    Name = "Amsterdam",
                    Latitude = 52.3676,
                    Longitude = 4.9041
                }
            }
        };

        // Act: optimise the route
        var result = _strategy.Optimise(matches);

        // Assert: route should contain all stops and a calculated distance
        Assert.NotNull(result);
        Assert.NotNull(result.Stops);
        Assert.NotEmpty(result.Stops);
        Assert.Equal(3, result.Stops.Count);
        Assert.True(result.TotalDistance > 0);
        Assert.Equal("nearest-neighbour", result.Strategy);
    }

    [Fact]
    public void ShouldReturnEmptyRouteForEmptyMatches()
    {
        // Arrange: no matches provided
        var matches = new List<MatchWithCityDto>();

        // Act: optimise an empty match list
        var result = _strategy.Optimise(matches);

        // Assert: route should be empty with zero total distance
        Assert.NotNull(result);
        Assert.NotNull(result.Stops);
        Assert.Empty(result.Stops);
        Assert.Equal(0, result.TotalDistance);
        Assert.Equal("nearest-neighbour", result.Strategy);
    }

    [Fact]
    public void ShouldPickNearestCityWhenMultipleMatchesOnSameDay()
    {
        // Arrange: two candidate cities exist on the same day
        var matches = new List<MatchWithCityDto>
        {
            new()
            {
                Kickoff = "2026-06-10T15:00:00",
                City = new City
                {
                    Name = "London",
                    Latitude = 51.5074,
                    Longitude = -0.1278
                }
            },
            new()
            {
                Kickoff = "2026-06-11T18:00:00",
                City = new City
                {
                    Name = "Paris",
                    Latitude = 48.8566,
                    Longitude = 2.3522
                }
            },
            new()
            {
                Kickoff = "2026-06-11T20:00:00",
                City = new City
                {
                    Name = "Berlin",
                    Latitude = 52.5200,
                    Longitude = 13.4050
                }
            }
        };

        // Act: optimise the route
        var result = _strategy.Optimise(matches);

        // Assert: the nearest same-day city should be selected
        Assert.NotNull(result);
        Assert.Equal(2, result.Stops.Count);
        Assert.Equal("London", result.Stops[0].City.Name);
        Assert.Equal("Paris", result.Stops[1].City.Name);
        Assert.Equal("nearest-neighbour", result.Strategy);
    }
}
