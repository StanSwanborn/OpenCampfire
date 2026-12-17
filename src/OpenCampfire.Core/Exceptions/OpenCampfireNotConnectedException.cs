namespace OpenCampfire.Core.Exceptions;

public sealed class OpenCampfireNotConnectedException()
    : InvalidOperationException("OpenCampfire is not connected to Discord.")
{
}
