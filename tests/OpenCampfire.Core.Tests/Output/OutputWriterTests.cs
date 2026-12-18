using OpenCampfire.Core.Output;
using OpenCampfire.Core.Output.Abstractions;
using Xunit;

namespace OpenCampfire.Core.Tests.Output;

public sealed class FileOutputWriterTests : IDisposable
{
    private readonly string _directory;
    private readonly string _logPath;

    public FileOutputWriterTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "opencampfire-output-tests", Guid.NewGuid().ToString("n"));
        _logPath = Path.Combine(_directory, "opencampfire.log");
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void WriteLine_AppendsTimestampedLineToFile()
    {
        var writer = new FileOutputWriter(_logPath);

        writer.WriteLine("hello world");

        string[] lines = File.ReadAllLines(_logPath);
        Assert.Single(lines);
        Assert.EndsWith("INFO hello world", lines[0]);
    }

    [Fact]
    public void WriteErrorLine_UsesErrorSeverity()
    {
        var writer = new FileOutputWriter(_logPath);

        writer.WriteErrorLine("boom");

        string[] lines = File.ReadAllLines(_logPath);
        Assert.Single(lines);
        Assert.Contains("ERROR boom", lines[0]);
    }

    [Fact]
    public void MultipleWrites_AppendInOrder()
    {
        var writer = new FileOutputWriter(_logPath);

        writer.WriteLine("first");
        writer.WriteLine("second");
        writer.WriteErrorLine("third");

        string[] lines = File.ReadAllLines(_logPath);
        Assert.Equal(3, lines.Length);
        Assert.Contains("INFO first", lines[0]);
        Assert.Contains("INFO second", lines[1]);
        Assert.Contains("ERROR third", lines[2]);
    }
}

public sealed class CompositeOutputWriterTests
{
    private sealed class RecordingWriter : IOutputWriter
    {
        public readonly List<string> Lines = [];
        public readonly List<string> ErrorLines = [];

        public void WriteLine(string message) => Lines.Add(message);
        public void WriteErrorLine(string message) => ErrorLines.Add(message);
    }

    [Fact]
    public void WriteLine_FansOutToAllWriters()
    {
        var first = new RecordingWriter();
        var second = new RecordingWriter();
        var composite = new CompositeOutputWriter(first, second);

        composite.WriteLine("line");

        Assert.Equal(["line"], first.Lines);
        Assert.Equal(["line"], second.Lines);
    }

    [Fact]
    public void WriteErrorLine_FansOutToAllWriters()
    {
        var first = new RecordingWriter();
        var composite = new CompositeOutputWriter(first);

        composite.WriteErrorLine("err");

        Assert.Equal(["err"], first.ErrorLines);
        Assert.Empty(first.Lines);
    }
}

public sealed class OutputPathsTests
{
    [Fact]
    public void LogFilePath_UsesPlatformStateDirectory()
    {
        string logPath = OutputPaths.LogFilePath;

        Assert.EndsWith(
            "OpenCampfire" + Path.DirectorySeparatorChar + OutputPaths.FileName,
            logPath);
    }

    [Fact]
    public void EnsureStateDirectory_CreatesDirectory()
    {
        string directory = OutputPaths.EnsureStateDirectory();

        Assert.True(Directory.Exists(directory));
    }
}
