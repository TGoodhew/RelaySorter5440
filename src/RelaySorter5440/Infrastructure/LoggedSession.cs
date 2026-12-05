using RelaySorter5440.Session;

namespace RelaySorter5440.Infrastructure;

/// <summary>Wraps a session and logs every write, read, serial poll and clear (with address) to the session log.</summary>
public sealed class LoggedSession(IVisaSession inner, SessionLog log) : IVisaSession
{
    public string Name => inner.Name;
    public string Resource => inner.Resource;

    public int TimeoutMs
    {
        get => inner.TimeoutMs;
        set => inner.TimeoutMs = value;
    }

    public void Write(string command)
    {
        log.Io(Name, Resource, "WRITE", command);
        try { inner.Write(command); }
        catch (Exception ex) { log.Io(Name, Resource, "ERROR", $"write failed: {ex.Message}"); throw; }
    }

    public string ReadString()
    {
        try
        {
            var reply = inner.ReadString();
            log.Io(Name, Resource, "READ ", reply);
            return reply;
        }
        catch (Exception ex) { log.Io(Name, Resource, "ERROR", $"read failed: {ex.Message}"); throw; }
    }

    public int ReadStatusByte()
    {
        try
        {
            var stb = inner.ReadStatusByte();
            log.Io(Name, Resource, "SPOLL", stb.ToString(System.Globalization.CultureInfo.InvariantCulture), quiet: true);
            return stb;
        }
        catch (Exception ex) { log.Io(Name, Resource, "ERROR", $"serial poll failed: {ex.Message}"); throw; }
    }

    public void Clear()
    {
        log.Io(Name, Resource, "CLEAR", "selected device clear");
        inner.Clear();
    }

    public void Dispose() => inner.Dispose();
}
