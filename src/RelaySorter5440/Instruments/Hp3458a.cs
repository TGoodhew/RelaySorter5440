using RelaySorter5440.Infrastructure;

namespace RelaySorter5440.Instruments;

public sealed record MeterError(int Code, string Text)
{
    public override string ToString() => $"{Code},\"{Text}\"";
}

/// <summary>
/// HP/Agilent 3458A, native command set, used here only as a DC voltmeter on the 100 mV range.
/// Readings are taken one at a time with TRIG SGL. Nothing calibration-related is ever sent
/// (no CAL, ACAL, SCAL, CALSTR or SECURE), so a meter with a cal-RAM warning is safe to use.
/// </summary>
public sealed class Hp3458a(IVisaSession io)
{
    public IVisaSession Io => io;
    public int ReadingTimeoutMs { get; set; } = 30_000;
    public double Nplc { get; private set; } = double.NaN;

    /// <summary>Device clear, stops free-run, drains the errors present (returned), then PRESET NORM and DCV 100 mV.</summary>
    public (List<MeterError> Errors, int AuxErr) Initialise()
    {
        io.TimeoutMs = 15_000;
        io.Clear();
        io.Write("END ALWAYS");
        io.Write("TRIG HOLD");
        var startup = ReadErrorQueue();
        var aux = ReadAuxErr();
        io.Write("PRESET NORM");
        io.Write("OFORMAT ASCII");
        io.Write("TRIG HOLD");
        io.Write("NRDGS 1,AUTO");
        io.Write("MATH OFF");
        io.Write("DCV 0.1");      // 100 mV range: 10 nV resolution, >10 GΩ input
        io.Write("FIXEDZ OFF");
        io.Write("AZERO ON");
        io.Write("NDIG 8");
        return (startup, aux);
    }

    public string Id() => io.Query("ID?").Trim();

    public void SetNplc(double nplc)
    {
        if (nplc == Nplc) return;
        io.Write($"NPLC {Num.Cmd(nplc)}");
        Nplc = nplc;
    }

    public List<MeterError> ReadErrorQueue()
    {
        var list = new List<MeterError>();
        for (var i = 0; i < 32; i++)
        {
            var e = ParseErrStr(io.Query("ERRSTR?"));
            if (e.Code == 0) break;
            list.Add(e);
        }
        return list;
    }

    public int ReadAuxErr()
    {
        try { return (int)Num.Parse(io.Query("AUXERR?")); }
        catch (FormatException) { return -1; }
    }

    public static MeterError ParseErrStr(string reply)
    {
        var r = reply.Trim();
        var comma = r.IndexOf(',');
        var codeText = comma > 0 ? r[..comma] : r;
        var text = comma > 0 ? r[(comma + 1)..].Trim().Trim('"') : "";
        return Num.TryParse(codeText, out var c) ? new MeterError((int)c, text) : new MeterError(-1, r);
    }

    /// <summary>One TRIG SGL reading (V). ±1E38 means overload.</summary>
    public double Read()
    {
        var reply = io.WithTimeout(ReadingTimeoutMs, () => io.Query("TRIG SGL"));
        return Num.Parse(reply);
    }

    /// <summary>Average of <paramref name="count"/> readings.</summary>
    public double ReadAverage(int count)
    {
        var sum = 0.0;
        for (var i = 0; i < count; i++) sum += Read();
        return sum / count;
    }
}
