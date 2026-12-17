namespace OpenCampfire.Contracts;

/// <summary>Describes the endpoint encoded in a stream ticket.</summary>
public sealed record StreamEndpointResponse(string Endpoint, int Port);
