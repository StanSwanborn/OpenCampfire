namespace OpenCampfire.Output.Abstractions;

internal interface IOutputWriter
{
    void WriteLine(string message);
    void WriteErrorLine(string message);
    void WriteWarningLine(string message);
}