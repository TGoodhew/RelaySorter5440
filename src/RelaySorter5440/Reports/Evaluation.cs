using RelaySorter5440.Model;
using RelaySorter5440.Session;

namespace RelaySorter5440.Reports;

/// <summary>One contact reading, as written to / read back from measurements.csv.</summary>
public sealed record Row(string Session, string Unit, string Designator, string TypeId, int Pole, Side Side,
    Phase Phase, int Cycle, double Ohms, double EmfV, bool Open)
{
    public string Label => $"{Unit}:{Designator}";
}

/// <summary>Statistics for one contact path (pole + side) of one relay.</summary>
public sealed class ContactStats
{
    public int Pole { get; init; }
    public Side Side { get; init; }
    public double AsFoundOhms { get; set; } = double.NaN;
    public int Cycles { get; set; }
    public int CycleOpens { get; set; }
    public double CycleMedian { get; set; } = double.NaN;
    public double CycleMax { get; set; } = double.NaN;
    public double CycleMin { get; set; } = double.NaN;
    public double Spread => double.IsNaN(CycleMax) ? double.NaN : CycleMax - CycleMin;
    /// <summary>Thermal EMF with the coil hot (NO contacts, Full plan). NaN if not measured.</summary>
    public double HotEmfV { get; set; } = double.NaN;
    /// <summary>Largest |EMF| seen in any reading (cold or hot).</summary>
    public double MaxAbsEmfV { get; set; } = double.NaN;
    public List<string> Fails { get; } = [];

    public string Name => $"pole {Pole} {Side}";
}

/// <summary>Judgement of one relay from its contact readings plus its run summary.</summary>
public sealed class RelayEvaluation
{
    public required string Unit { get; init; }
    public required string Designator { get; init; }
    public required string TypeId { get; init; }
    public string Session { get; init; } = "";
    public List<ContactStats> Contacts { get; } = [];
    public double PullInV { get; set; } = double.NaN;
    public double DropOutV { get; set; } = double.NaN;
    public double CoilOhms { get; set; } = double.NaN;
    public List<string> Fails { get; } = [];

    public string Label => $"{Unit}:{Designator}";
    public bool Pass => Fails.Count == 0;

    public double WorstCycleMax => Max(Contacts.Select(c => c.CycleMax));
    public double WorstAsFound => Max(Contacts.Select(c => c.AsFoundOhms));
    public double WorstSpread => Max(Contacts.Select(c => c.Spread));
    public double WorstHotEmf => Max(Contacts.Select(c => Math.Abs(c.HotEmfV)));
    public double WorstAnyEmf => Max(Contacts.Select(c => c.MaxAbsEmfV));
    /// <summary>Hot EMF if measured, else the worst EMF seen cold.</summary>
    public double EmfForRanking => double.IsNaN(WorstHotEmf) ? WorstAnyEmf : WorstHotEmf;

    /// <summary>Lower is better. Each term is normalised by its limit.</summary>
    public double Score(AppSettings s)
    {
        var r = Nz(WorstCycleMax) / s.MaxContactOhms;
        var sp = Nz(WorstSpread) / s.MaxSpreadOhms;
        var e = Nz(EmfForRanking) / s.MaxThermalEmfV;
        return Fails.Count * 1000 + r + sp + e;
    }

    private static double Nz(double v) => double.IsNaN(v) ? 0 : double.IsInfinity(v) ? 1e6 : v;

    private static double Max(IEnumerable<double> values)
    {
        var finiteOrInf = values.Where(v => !double.IsNaN(v)).ToList();
        return finiteOrInf.Count == 0 ? double.NaN : finiteOrInf.Max();
    }

    /// <summary>Builds the evaluation from the rows of one relay in one session.</summary>
    public static RelayEvaluation From(IReadOnlyList<Row> rows, RelayType? type, AppSettings s,
        double pullIn = double.NaN, double dropOut = double.NaN, double coilOhms = double.NaN)
    {
        var first = rows[0];
        var ev = new RelayEvaluation
        {
            Unit = first.Unit, Designator = first.Designator, TypeId = first.TypeId, Session = first.Session,
            PullInV = pullIn, DropOutV = dropOut, CoilOhms = coilOhms,
        };

        foreach (var g in rows.GroupBy(r => (r.Pole, r.Side)).OrderBy(g => g.Key.Pole).ThenBy(g => g.Key.Side))
        {
            var c = new ContactStats { Pole = g.Key.Pole, Side = g.Key.Side };
            var asFound = g.Where(r => r.Phase == Phase.AsFound).ToList();
            if (asFound.Count > 0) c.AsFoundOhms = asFound[0].Open ? double.PositiveInfinity : asFound[0].Ohms;

            var cyc = g.Where(r => r.Phase == Phase.Cycle).ToList();
            c.Cycles = cyc.Count;
            c.CycleOpens = cyc.Count(r => r.Open);
            var made = cyc.Where(r => !r.Open && double.IsFinite(r.Ohms)).Select(r => r.Ohms).OrderBy(v => v).ToList();
            if (made.Count > 0)
            {
                c.CycleMin = made[0];
                c.CycleMax = c.CycleOpens > 0 ? double.PositiveInfinity : made[^1];
                c.CycleMedian = made[made.Count / 2];
            }
            else if (c.CycleOpens > 0) c.CycleMax = double.PositiveInfinity;

            var hot = g.Where(r => r.Phase == Phase.Hot && !r.Open && double.IsFinite(r.EmfV)).ToList();
            if (hot.Count > 0) c.HotEmfV = hot.OrderByDescending(r => Math.Abs(r.EmfV)).First().EmfV;
            var emfs = g.Where(r => !r.Open && double.IsFinite(r.EmfV)).Select(r => Math.Abs(r.EmfV)).ToList();
            if (emfs.Count > 0) c.MaxAbsEmfV = emfs.Max();

            if (c.CycleOpens > 0) c.Fails.Add($"open on {c.CycleOpens}/{c.Cycles} closures");
            else if (c.CycleMax > s.MaxContactOhms) c.Fails.Add($"R max {c.CycleMax * 1e3:0.0} mΩ");
            if (c.Spread > s.MaxSpreadOhms) c.Fails.Add($"spread {c.Spread * 1e3:0.0} mΩ");
            if (Math.Abs(c.HotEmfV) > s.MaxThermalEmfV) c.Fails.Add($"EMF {c.HotEmfV * 1e6:+0.00;-0.00} µV");
            if (c.Cycles == 0) c.Fails.Add("not cycled");
            ev.Contacts.Add(c);
            ev.Fails.AddRange(c.Fails.Select(f => $"{c.Name}: {f}"));
        }

        if (type is not null)
        {
            var expected = type.ContactPaths;
            var cycled = ev.Contacts.Count(c => c.Cycles > 0);
            if (cycled < expected) ev.Fails.Add($"only {cycled}/{expected} contacts cycled");
            if (double.IsPositiveInfinity(pullIn)) ev.Fails.Add("did not pull in");
            else if (double.IsFinite(pullIn) && pullIn > s.MaxPullInFraction * type.CoilVolts)
                ev.Fails.Add($"pull-in {pullIn:0.00} V");
        }
        return ev;
    }
}
