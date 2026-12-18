namespace OpenCampfire.App.Locking;

/// <summary>
/// A single-instance guard: OpenCampfire.App is meant to run as exactly one
/// long-lived process per user. The lock is an exclusive file held for the
/// lifetime of the owning instance; a second instance fails to acquire it and
/// is expected to bail out immediately instead of double-connecting to Discord
/// or double-capturing the screen.
/// </summary>
public sealed class InstanceLock : IDisposable
{
    private FileStream? _lockFile;

    /// <summary>
    /// Attempts to acquire the single-instance lock.
    /// </summary>
    /// <returns>The held lock, or <c>null</c> if another instance already holds it.</returns>
    public static InstanceLock? TryAcquire()
    {
        string lockDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OpenCampfire"
        );

        Directory.CreateDirectory(lockDirectory);

        try
        {
            // FileShare.None makes the open exclusive: no other process can
            // open this file while we hold it.
            FileStream lockFile = new(
                Path.Combine(lockDirectory, "app.lock"),
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None
            );
            return new InstanceLock(lockFile);
        }
        catch (IOException)
        {
            return null;
        }
    }

    private InstanceLock(FileStream lockFile) => _lockFile = lockFile;

    public void Dispose()
    {
        // Closing the stream releases the exclusive lock.
        _lockFile?.Dispose();
        _lockFile = null;
    }
}
