using Microsoft.AspNetCore.SignalR;     // Hub

namespace RigPulse.Api.Hubs;

// The meeting point. It is empty on purpose: browsers only LISTEN,
// and the API sends messages from outside
public class TelemetryHub : Hub
{
}