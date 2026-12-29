using Microsoft.AspNetCore.SignalR;        // SignalR hub types for real-time communication.

namespace RigPulse.Api.Hubs;

// SignalR uses this Hub subclass as the connection endpoint at /hubs/telemetry.
// The class needs no client-callable methods.
// ReadingEndpoints and AlertPublisher receive IHubContext<TelemetryHub> to send the readings
// and alerts events from outside the hub.
public class TelemetryHub : Hub
{
}
