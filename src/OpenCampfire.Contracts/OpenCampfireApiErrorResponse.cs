namespace OpenCampfire.Contracts;

/// <summary>Contains the safe error details returned by the local OpenCampfire API.</summary>
public sealed record OpenCampfireApiErrorResponse(string? Title, string? Detail, int? Status);
