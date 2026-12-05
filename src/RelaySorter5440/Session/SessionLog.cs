using System.Text;
using Spectre.Console;

namespace RelaySorter5440.Session;

/// <summary>
/// The session log (session.log): every GPIB write/read/serial poll with timestamp, address and the exact
/// string, every prompt and the operator's answer, and notes. Lines written before the session folder
/// exists (configuration screen, probe) are buffered and flushed into the file once it is opened.
/// </summary>
public sealed class SessionLog : IDisposable
{
    private readonly Lock _gate = new();
    private readonly List<string> _buffer = [];
    private StreamWriter? _writer;

    /// <summary>Echo GPIB traffic to the screen as it happens.</summary>
    public bool ShowTraffic { get; set; }

    public string? FilePath { get; private set; }

    public void Open(string path)
    {
        lock (_gate)
        {
            _writer?.Dispose();
            FilePath = path;
            _writer = new StreamWriter(path, append: true, new UTF8Encoding(false)) { AutoFlush = true };
            foreach (var line in _buffer) _writer.WriteLine(line);
            _buffer.Clear();
        }
    }

    public void Io(string name, string resource, string direction, string text, bool quiet = false)
    {
        // Show control characters so the log is an exact record of the string on the wire.
        var shown = text.Replace("\r", "\\r").Replace("\n", "\\n");
        Write($"{name,-6} {resource,-18} {direction} {shown}");
        if (ShowTraffic && !quiet)
        {
            var colour = direction switch { "WRITE" => "cyan", "READ " => "green", "ERROR" => "red", _ => "grey" };
            AnsiConsole.MarkupLineInterpolated($"[{colour}]  {name} {direction} {shown}[/]");
        }
    }

    public void Prompt(string question, string answer) =>
        Write($"PROMPT {Flatten(question)}  =>  ANSWER {Flatten(answer)}");

    public void Note(string text) => Write($"NOTE   {Flatten(text)}");

    public void Warn(string text) => Write($"WARN   {Flatten(text)}");

    private static string Flatten(string s) => s.Replace("\r", " ").Replace("\n", " | ");

    private void Write(string body)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {body}";
        lock (_gate)
        {
            if (_writer is null) _buffer.Add(line);
            else _writer.WriteLine(line);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }
}
