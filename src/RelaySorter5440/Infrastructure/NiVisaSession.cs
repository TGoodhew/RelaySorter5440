using Ivi.Visa;

namespace RelaySorter5440.Infrastructure;

/// <summary>
/// Real instrument session through the IVI VISA.NET API (NI-VISA implementation). Writes end with LF and
/// EOI; reads stop at LF (termination character enabled) or EOI.
/// </summary>
public sealed class NiVisaSession : IVisaSession
{
    private readonly IMessageBasedSession _session;

    public string Name { get; }
    public string Resource { get; }

    public NiVisaSession(string resource, string name, int openTimeoutMs = 3000)
    {
        Name = name;
        Resource = resource;
        _session = Open(resource, openTimeoutMs);
        _session.TerminationCharacter = (byte)'\n';
        _session.TerminationCharacterEnabled = true;
        _session.SendEndEnabled = true;
        _session.TimeoutMilliseconds = 10_000;
    }

    private static IMessageBasedSession Open(string resource, int timeoutMs)
    {
        try
        {
            return (IMessageBasedSession)GlobalResourceManager.Open(resource, AccessModes.None, timeoutMs);
        }
        catch (Exception ex) when (ex is VisaException or TypeInitializationException or InvalidOperationException
                                       or System.IO.FileNotFoundException)
        {
            // GlobalResourceManager discovers VISA.NET implementations from the IVI registry. If that fails
            // under .NET (it looks for .NET Framework assemblies), open through NI's resource manager directly.
            using var rm = new NationalInstruments.Visa.ResourceManager();
            return (IMessageBasedSession)rm.Open(resource, AccessModes.None, timeoutMs);
        }
    }

    public int TimeoutMs
    {
        get => _session.TimeoutMilliseconds;
        set => _session.TimeoutMilliseconds = value;
    }

    public void Write(string command) => _session.RawIO.Write(command + "\n");

    public string ReadString() => _session.RawIO.ReadString().TrimEnd('\r', '\n');

    public int ReadStatusByte() => (int)_session.ReadStatusByte();

    public void Clear() => _session.Clear();

    public void Dispose() => _session.Dispose();
}
