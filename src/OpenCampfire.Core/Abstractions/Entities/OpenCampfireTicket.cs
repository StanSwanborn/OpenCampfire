using System.Net;

namespace OpenCampfire.Core.Abstractions.Entities;

internal record OpenCampfireTicket
{
    public required IPEndPoint IpEndpoint { get; init; }
}