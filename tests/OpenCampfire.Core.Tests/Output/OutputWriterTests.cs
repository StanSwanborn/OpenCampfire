using OpenCampfire.Output.Abstractions;
using OpenCampfire.Output.Constants;
using OpenCampfire.Output.Writers;
using OpenCampfire.Output;
using System.Reflection;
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
    public void WriteLine_AppendsTimestampedInfoLineToFile()
    {
        var writer = new FileOutputWriter(_logPath);

        writer.WriteLine("hello world");

        string[] lines = File.ReadAllLines(_logPath);
        Assert.Single(lines);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} INFO hello world$", lines[0]);
    }

    [Fact]
    public void WriteErrorLine_UsesErrorSeverity()
    {
        var writer = new FileOutputWriter(_logPath);

        writer.WriteErrorLine("boom");

        string[] lines = File.ReadAllLines(_logPath);
        Assert.Single(lines);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} ERROR boom$", lines[0]);
    }

    [Fact]
    public void WriteWarningLine_UsesWarningSeverity()
    {
        var writer = new FileOutputWriter(_logPath);

        writer.WriteWarningLine("careful");

        string[] lines = File.ReadAllLines(_logPath);
        Assert.Single(lines);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} WARN careful$", lines[0]);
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
        Assert.EndsWith("INFO first", lines[0]);
        Assert.EndsWith("INFO second", lines[1]);
        Assert.EndsWith("ERROR third", lines[2]);
    }
}

public sealed class OpenCampfireOutputTests : IDisposable
{
    private static readonly FieldInfo WritersField =
        typeof(OpenCampfireOutput).GetField("_writers", BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly List<IOutputWriter> _writers = (List<IOutputWriter>)WritersField.GetValue(null)!;
    private readonly List<IOutputWriter> _originalWriters = [.. ((List<IOutputWriter>)WritersField.GetValue(null)!)];

    public OpenCampfireOutputTests()
    {
        // Start each test from a clean writer set so default writers from
        // earlier tests don't leak in.
        _writers.Clear();
    }

    public void Dispose()
    {
        // Restore the writers that were registered before the test ran.
        _writers.Clear();
        _writers.AddRange(_originalWriters);
    }

    [Fact]
    public void WriteLine_AttributesLineToCallingAssembly()
    {
        _writers.Add(new RecordingWriter());

        OpenCampfireOutput.WriteLine("hello");

        // Other tests may have fanned lines out to the same recorder list, so
        // just verify this line made it through with the expected attribution.
        Assert.Contains(
            "[OpenCampfire.Core.Tests] INFO: hello",
            ((RecordingWriter)_writers[0]).Lines);
    }

    [Fact]
    public void WriteErrorLine_UsesErrorSeverity()
    {
        _writers.Add(new RecordingWriter());
        var recorder = (RecordingWriter)_writers[^1];

        OpenCampfireOutput.WriteErrorLine("boom");

        Assert.Contains("[OpenCampfire.Core.Tests] ERROR: boom", recorder.ErrorLines);
        Assert.DoesNotContain("[OpenCampfire.Core.Tests] ERROR: boom", recorder.Lines);
    }

    [Fact]
    public void WriteWarningLine_UsesWarningSeverity()
    {
        _writers.Add(new RecordingWriter());
        var recorder = (RecordingWriter)_writers[^1];

        OpenCampfireOutput.WriteWarningLine("careful");

        Assert.Contains("[OpenCampfire.Core.Tests] WARN: careful", recorder.WarningLines);
    }

    [Fact]
    public void WriteLine_FansOutToAllRegisteredWriters()
    {
        var first = new RecordingWriter();
        var second = new RecordingWriter();
        _writers.AddRange([first, second]);

        OpenCampfireOutput.WriteLine("line");

        Assert.Contains("[OpenCampfire.Core.Tests] INFO: line", first.Lines);
        Assert.Contains("[OpenCampfire.Core.Tests] INFO: line", second.Lines);
    }

    private sealed class RecordingWriter : IOutputWriter
    {
        public readonly List<string> Lines = [];
        public readonly List<string> ErrorLines = [];
        public readonly List<string> WarningLines = [];

        public void WriteLine(string message) => Lines.Add(message);
        public void WriteErrorLine(string message) => ErrorLines.Add(message);
        public void WriteWarningLine(string message) => WarningLines.Add(message);
    }
}

public sealed class OutputPathsTests
{
    [Fact]
    public void LogFilePath_LivesUnderPlatformStateDirectory()
    {
        string logPath = OutputPaths.LogFilePath;

        Assert.Equal(Path.Combine(OutputPaths.StateDirectory, OutputPaths.FileName), logPath);
        Assert.EndsWith(
            "OpenCampfire" + Path.DirectorySeparatorChar + OutputPaths.FileName,
            logPath);
    }
}
