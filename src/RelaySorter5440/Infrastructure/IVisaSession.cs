namespace RelaySorter5440.Infrastructure;

/// <summary>
/// Minimal message-based GPIB session used by the instrument drivers. Implemented by the real NI-VISA
/// session and by the simulated instruments, so the drivers and procedures are the same in both modes.
/// </summary>
public interface IVisaSession : IDisposable
{
    /// <summary>Short name for logs, e.g. "3458A".</summary>
    string Name { get; }

    /// <summary>VISA resource string, e.g. GPIB0::22::INSTR.</summary>
    string Resource { get; }

    int TimeoutMs { get; set; }

    /// <summary>Sends one program message. The implementation appends LF and asserts EOI.</summary>
    void Write(string command);

    /// <summary>Reads one response (up to LF or EOI), without the terminator.</summary>
    string ReadString();

    /// <summary>GPIB serial poll. Reads the status byte without sending a program message.</summary>
    int ReadStatusByte();

    /// <summary>GPIB selected device clear (SDC).</summary>
    void Clear();
}

public static class VisaSessionExtensions
{
    public static string Query(this IVisaSession s, string command)
    {
        s.Write(command);
        return s.ReadString();
    }

    /// <summary>Runs <paramref name="action"/> with a temporary I/O timeout.</summary>
    public static T WithTimeout<T>(this IVisaSession s, int timeoutMs, Func<T> action)
    {
        var old = s.TimeoutMs;
        s.TimeoutMs = timeoutMs;
        try { return action(); }
        finally { s.TimeoutMs = old; }
    }
}
