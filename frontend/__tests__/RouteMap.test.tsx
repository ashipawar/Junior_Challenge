import React from 'react';
import { render, screen } from '@testing-library/react';
import RouteMap from '../src/components/RouteMap';
import { OptimisedRoute } from '../src/types';

// Mock react-leaflet so tests focus only on component rendering logic
jest.mock('react-leaflet', () => ({
  MapContainer: ({ children }: { children: React.ReactNode }) => (
    <div data-testid="map-container">{children}</div>
  ),
  TileLayer: () => <div data-testid="tile-layer" />,
  Marker: ({ children }: { children: React.ReactNode }) => (
    <div data-testid="marker">{children}</div>
  ),
  Popup: ({ children }: { children: React.ReactNode }) => (
    <div data-testid="popup">{children}</div>
  ),
  Polyline: () => <div data-testid="polyline" />,
}));

describe('RouteMap', () => {
  // Shared origin city used across all test scenarios
  const originCity = {
    id: 'city-atlanta',
    name: 'Atlanta',
    country: 'USA',
    latitude: 33.749,
    longitude: -84.388,
    stadium: 'Mercedes-Benz Stadium',
    accommodationPerNight: 180,
  };

  // Route simulating a realistic multi-stop journey
  const mockRoute: OptimisedRoute = {
    stops: [
      {
        stopNumber: 1,
        city: {
          id: 'city-mexico-city',
          name: 'Mexico City',
          country: 'Mexico',
          latitude: 19.3029,
          longitude: -99.1505,
          stadium: 'Estadio Azteca',
          accommodationPerNight: 110,
        },
        match: {
          id: 'match-1',
          homeTeam: { id: 'team-mexico', name: 'Mexico', code: 'MEX', group: 'A' },
          awayTeam: {
            id: 'team-south-africa',
            name: 'South Africa',
            code: 'RSA',
            group: 'A',
          },
          city: {
            id: 'city-mexico-city',
            name: 'Mexico City',
            country: 'Mexico',
            latitude: 19.3029,
            longitude: -99.1505,
            stadium: 'Estadio Azteca',
            accommodationPerNight: 110,
          },
          kickoff: '2026-06-11T17:00:00Z',
          group: 'A',
          matchDay: 1,
          ticketPrice: 120,
        },
        distanceFromPrevious: 0,
      },
      {
        stopNumber: 2,
        city: {
          id: 'city-new-york',
          name: 'New York / New Jersey',
          country: 'USA',
          latitude: 40.8128,
          longitude: -74.0742,
          stadium: 'MetLife Stadium',
          accommodationPerNight: 300,
        },
        match: {
          id: 'match-5',
          homeTeam: { id: 'team-brazil', name: 'Brazil', code: 'BRA', group: 'C' },
          awayTeam: { id: 'team-morocco', name: 'Morocco', code: 'MAR', group: 'C' },
          city: {
            id: 'city-new-york',
            name: 'New York / New Jersey',
            country: 'USA',
            latitude: 40.8128,
            longitude: -74.0742,
            stadium: 'MetLife Stadium',
            accommodationPerNight: 300,
          },
          kickoff: '2026-06-12T19:00:00Z',
          group: 'C',
          matchDay: 1,
          ticketPrice: 175,
        },
        distanceFromPrevious: 3373.85,
      },
      {
        stopNumber: 3,
        city: {
          id: 'city-kansas-city',
          name: 'Kansas City',
          country: 'USA',
          latitude: 39.0489,
          longitude: -94.4839,
          stadium: 'GEHA Field at Arrowhead',
          accommodationPerNight: 120,
        },
        match: {
          id: 'match-12',
          homeTeam: { id: 'team-sweden', name: 'Sweden', code: 'SWE', group: 'F' },
          awayTeam: { id: 'team-tunisia', name: 'Tunisia', code: 'TUN', group: 'F' },
          city: {
            id: 'city-kansas-city',
            name: 'Kansas City',
            country: 'USA',
            latitude: 39.0489,
            longitude: -94.4839,
            stadium: 'GEHA Field at Arrowhead',
            accommodationPerNight: 120,
          },
          kickoff: '2026-06-14T21:00:00Z',
          group: 'F',
          matchDay: 1,
          ticketPrice: 75,
        },
        distanceFromPrevious: 1747.27,
      },
    ],
    totalDistance: 5121.12,
    strategy: 'nearest-neighbour',
    feasible: true,
    warnings: [],
    countriesVisited: ['Mexico', 'USA'],
    missingCountries: [],
  };

  it('renders a placeholder message when no route is provided', () => {
    // Verifies fallback UI when route data is not available
    render(<RouteMap route={null} originCity={null} />);

    expect(
      screen.getByText(/validate a route to see it displayed on the map/i)
    ).toBeTruthy();
  });

  it('renders the map container when a valid route is provided', () => {
    // Ensures the map initializes correctly when route data exists
    render(<RouteMap route={mockRoute} originCity={originCity} />);

    expect(screen.getByTestId('map-container')).toBeTruthy();
  });

  it('renders markers corresponding to route stops', () => {
    // Confirms each route stop results in a rendered marker
    render(<RouteMap route={mockRoute} originCity={originCity} />);

    const markers = screen.getAllByTestId('marker');
    expect(markers.length).toBeGreaterThanOrEqual(3);
  });

  it('renders stop number, team names, and kickoff date in popup content', () => {
    // Verifies the exact frontend task requirement inside marker popups
    render(<RouteMap route={mockRoute} originCity={originCity} />);

    expect(screen.getByText('Stop 1')).toBeTruthy();
    expect(screen.getByText('Mexico vs South Africa')).toBeTruthy();
    expect(
      screen.getByText(new Date('2026-06-11T17:00:00Z').toLocaleDateString())
    ).toBeTruthy();
  });

  it('handles empty route stops without crashing', () => {
    // Validates stability when route exists but contains no stops
    const emptyRoute: OptimisedRoute = {
      stops: [],
      totalDistance: 0,
      strategy: 'nearest-neighbour',
      feasible: false,
      warnings: [],
      countriesVisited: [],
      missingCountries: [],
    };

    render(<RouteMap route={emptyRoute} originCity={originCity} />);

    expect(screen.getByTestId('map-container')).toBeTruthy();
  });
});