namespace OpenCampfire.Core.Exceptions;

public sealed class OpenCampfireConnectionException(string message, Exception innerException)
    : Exception(message, innerException)
{
}
