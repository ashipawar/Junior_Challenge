/**
 * RouteMap — YOUR TASK (Frontend)
 *
 * Display the optimised travel route on an interactive map.
 *
 * ============================================================
 * WHAT WAS IMPLEMENTED:
 * ============================================================
 *
 * - Each stop's match details are rendered inside the marker Popup.
 * - For every stop, the following information is displayed:
 *     • Stop number
 *     • Team names (homeTeam vs awayTeam)
 *     • Kickoff date
 *
 * ============================================================
 * APPROACH:
 * ============================================================
 *
 * - Stops are grouped by city so multiple matches in the same city
 *   share a single marker.
 * - Each grouped marker renders one Popup containing all matches
 *   scheduled in that city.
 * - Match details are rendered using the provided CSS classes for
 *   consistent styling.
 *
 * ============================================================
 * ADDITIONAL NOTES:
 * ============================================================
 *
 * - The origin city is shown with a dedicated "Start" marker.
 * - A polyline connects the origin and all route stops in order.
 * - The component handles:
 *     • no route (placeholder UI)
 *     • empty stops array without crashing
 */

import { MapContainer, TileLayer, Marker, Popup, Polyline } from 'react-leaflet';
import { LatLngExpression, DivIcon } from 'leaflet';
import { OptimisedRoute, City, ItineraryStop } from '../types';

// Centre of North America
const MAP_CENTRE: LatLngExpression = [39, -98];

// Creates a multi-numbered marker icon (e.g., "2, 4" for stops within same city)
function createMultiNumberedIcon(numbers: number[]): DivIcon {
  const label = numbers.join(', ');
  const width = Math.max(28, 12 + label.length * 8);

  return new DivIcon({
    className: 'numbered-marker',
    html: `<div class="marker-number marker-multi">${label}</div>`,
    iconSize: [width, 28],
    iconAnchor: [width / 2, 14],
  });
}

// Creates a "Start" marker icon
function createStartIcon(): DivIcon {
  return new DivIcon({
    className: 'numbered-marker',
    html: `<div class="marker-start">Start</div>`,
    iconSize: [40, 28],
    iconAnchor: [20, 14],
  });
}

// Group stops by city so multiple matches in the same city share one marker
function groupStopsByCity(stops: ItineraryStop[]): Map<string, ItineraryStop[]> {
  const grouped = new Map<string, ItineraryStop[]>();

  stops.forEach((stop) => {
    const cityId = stop.city.id;

    if (!grouped.has(cityId)) {
      grouped.set(cityId, []);
    }

    grouped.get(cityId)!.push(stop);
  });

  return grouped;
}

interface RouteMapProps {
  route: OptimisedRoute | null;
  originCity: City | null;
}

function RouteMap({ route, originCity }: RouteMapProps) {
  // Show placeholder until a route is available
  if (!route) {
    return (
      <div className="route-map-placeholder">
        <h3>Route Map</h3>
        <p>Validate a route to see it displayed on the map.</p>
      </div>
    );
  }

  // Build polyline positions, starting from the origin if provided
  const positions: LatLngExpression[] = [];

  if (originCity) {
    positions.push([originCity.latitude, originCity.longitude]);
  }

  route.stops.forEach((stop) => {
    positions.push([stop.city.latitude, stop.city.longitude]);
  });

  return (
    <MapContainer
      center={MAP_CENTRE}
      zoom={3}
      style={{ height: '400px', width: '100%', borderRadius: '8px' }}
    >
      <TileLayer
        attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
        url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
      />

      {/* Start marker for the selected origin city */}
      {originCity && (
        <Marker
          position={[originCity.latitude, originCity.longitude]}
          icon={createStartIcon()}
        >
          <Popup>
            <strong>Start: {originCity.name}</strong>
            <br />
            <span style={{ fontSize: '0.85em', color: '#666' }}>
              {originCity.country}
            </span>
          </Popup>
        </Marker>
      )}

      {Array.from(groupStopsByCity(route.stops).entries()).map(([cityId, stops]) => {
        const firstStop = stops[0];
        const stopNumbers = stops.map((s) => s.stopNumber);

        return (
          <Marker
            key={cityId}
            position={[firstStop.city.latitude, firstStop.city.longitude]}
            icon={createMultiNumberedIcon(stopNumbers)}
          >
            <Popup>
              <strong>{firstStop.city.name}</strong>
              <br />
              <span style={{ fontSize: '0.85em', color: '#666' }}>
                {firstStop.city.country}
              </span>
              <hr
                style={{
                  margin: '0.5rem 0',
                  border: 'none',
                  borderTop: '1px solid #ddd',
                }}
              />

              {/* Render each stop's match details inside the popup */}
              {stops.map((stop) => (
                <div key={stop.stopNumber} className="popup-match">
                  <span className="popup-match-number">Stop {stop.stopNumber}</span>
                  <br />
                  <span>
                    {stop.match.homeTeam.name} vs {stop.match.awayTeam.name}
                  </span>
                  <br />
                  <span className="popup-match-date">
                    {new Date(stop.match.kickoff).toLocaleDateString()}
                  </span>
                </div>
              ))}
            </Popup>
          </Marker>
        );
      })}

      {/* Route line connecting the origin and all stops in travel order */}
      <Polyline positions={positions} color="#e94560" weight={3} />
    </MapContainer>
  );
}

export default RouteMap;