namespace OpenCampfire.Contracts;

public static class OpenCampfireApiDefaults
{
    public const int Port = 46150;
    public static Uri BaseAddress { get; } = new($"http://127.0.0.1:{Port}");
}
