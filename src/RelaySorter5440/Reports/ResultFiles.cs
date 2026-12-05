using System.Text;
using RelaySorter5440.Infrastructure;
using RelaySorter5440.Model;
using RelaySorter5440.Procedures;

namespace RelaySorter5440.Reports;

public enum Phase { AsFound, Hot, Cycle }

/// <summary>The relay in the jig: which unit it came from, its designator there, and its type.</summary>
public sealed record RelayUnderTest(string Unit, string Designator, RelayType Type)
{
    public string Label => $"{Unit}:{Designator}";
}

/// <summary>Summary of one relay run (relays.csv).</summary>
public sealed class RelayRun
{
    public required RelayUnderTest Relay { get; init; }
    public required string Plan { get; init; }
    public string Status { get; set; } = "Incomplete";
    public double CoilV { get; set; } = double.NaN;
    public double CoilA { get; set; } = double.NaN;
    public double CoilOhms => CoilA > 1e-4 ? CoilV / CoilA : double.NaN;
    public double PullInV { get; set; } = double.NaN;
    public double DropOutV { get; set; } = double.NaN;
    public int ExerciseCycles { get; set; }
    public double LeadOffsetV { get; set; } = double.NaN;
    public List<string> Notes { get; } = [];
}

/// <summary>
/// The session folder: results\yyyyMMdd-HHmmss\ with session.log, measurements.csv (one row per contact
/// reading) and relays.csv (one row per relay run). Rows are appended and flushed as they happen, so a
/// crash or quit loses nothing already measured.
/// </summary>
public sealed class ResultFiles
{
    public const string MeasurementsFile = "measurements.csv";
    public const string RelaysFile = "relays.csv";

    public static readonly string MeasurementsHeader =
        "Timestamp,Session,Unit,Designator,RelayType,Pole,Side,Phase,Cycle,CoilOn,CoilOnSeconds,IPos_A,INeg_A,VPos_V,VNeg_V,R_ohm,Emf_V,Open,Nplc";

    public static readonly string RelaysHeader =
        "Timestamp,Session,Unit,Designator,RelayType,Plan,Status,CoilV,CoilA,CoilOhms,PullInV,DropOutV,ExerciseCycles,LeadOffsetV,Notes";

    public string Folder { get; }
    public string SessionId { get; }

    public ResultFiles(string root)
    {
        SessionId = DateTime.Now.ToString("yyyyMMdd-HHmmss", Num.Inv);
        Folder = Path.Combine(root, SessionId);
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, MeasurementsFile), MeasurementsHeader + Environment.NewLine, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(Folder, RelaysFile), RelaysHeader + Environment.NewLine, new UTF8Encoding(false));
    }

    public void AddReading(RelayUnderTest r, int pole, Side side, Phase phase, int cycle, bool coilOn,
        double coilOnSeconds, ContactReading c)
    {
        var line = string.Join(",",
            Stamp(), SessionId, Csv(r.Unit), Csv(r.Designator), Csv(r.Type.Id), pole, side, phase, cycle,
            coilOn ? 1 : 0, F(coilOnSeconds), F(c.IPos), F(c.INeg), F(c.VPos), F(c.VNeg), F(c.Ohms), F(c.EmfV),
            c.Open ? 1 : 0, F(c.Nplc));
        Append(MeasurementsFile, line);
    }

    public void AddRun(RelayRun run)
    {
        var r = run.Relay;
        var line = string.Join(",",
            Stamp(), SessionId, Csv(r.Unit), Csv(r.Designator), Csv(r.Type.Id), Csv(run.Plan), Csv(run.Status),
            F(run.CoilV), F(run.CoilA), F(run.CoilOhms), F(run.PullInV), F(run.DropOutV), run.ExerciseCycles,
            F(run.LeadOffsetV), Csv(string.Join("; ", run.Notes)));
        Append(RelaysFile, line);
    }

    private void Append(string file, string line) =>
        File.AppendAllText(Path.Combine(Folder, file), line + Environment.NewLine, new UTF8Encoding(false));

    private static string Stamp() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", Num.Inv);

    public static string F(double v) =>
        double.IsNaN(v) ? "" : double.IsPositiveInfinity(v) ? "inf" : v.ToString("G9", Num.Inv);

    public static string Csv(string s) =>
        s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    // ------------------------------------------------------------------ reading back (for the ranking)

    /// <summary>Minimal CSV line splitter (handles quoted fields).</summary>
    public static List<string> Split(string line)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else sb.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',') { fields.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        fields.Add(sb.ToString());
        return fields;
    }

    public static double ParseField(string s) =>
        s.Length == 0 ? double.NaN : s == "inf" ? double.PositiveInfinity : Num.TryParse(s, out var v) ? v : double.NaN;
}
