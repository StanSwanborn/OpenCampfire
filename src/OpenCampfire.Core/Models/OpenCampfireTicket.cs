using System.Net;

namespace OpenCampfire.Core.Models;

internal record OpenCampfireTicket
{
    public required IPEndPoint IpEndpoint { get; init; }
}
