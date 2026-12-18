using OpenCampfire.Core.Output;
using OpenCampfire.Core.Options;
using SIPSorcery.Net;
using System.Net;

namespace OpenCampfire.Core.Adapters;

internal class NATAdapter(NATOptions natOptions)
{
    public Task<IPEndPoint> GetPublicEndpointAsync(CancellationToken cancellationToken = default)
    {
        AppOutput.WriteLine("Retrieving public UDP endpoint...");

        foreach (var (name, server) in natOptions.NATServers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                AppOutput.WriteLine($"Querying {name} ({server})...");
                var parts = server.Split(':');
                var host = parts[0];
                var port = int.Parse(parts[1]);

                var publicEndpoint = STUNClient.GetPublicIPEndPoint(host, port);

                if (publicEndpoint is not null)
                {
                    AppOutput.WriteLine($"✓ Public endpoint: {publicEndpoint}");
                    return Task.FromResult(publicEndpoint);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                AppOutput.WriteLine($"✗ STUN server {name} failed: {ex.Message}");
            }
        }

        throw new InvalidOperationException("Could not determine public UDP endpoint.");
    }
}