namespace OpenCampfire.Core.Exceptions.Systems;

public class UnsupportedOSException : Exception
{
    public UnsupportedOSException(string message) : base(message)
    {
        Console.Error.WriteLine($"Unsupported OS Exception: {message}");
    }
}