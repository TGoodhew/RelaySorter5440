using System.Text;
using RelaySorter5440.Infrastructure;
using RelaySorter5440.Model;
using RelaySorter5440.Session;
using Spectre.Console;

namespace RelaySorter5440.Reports;

/// <summary>One 5440B position and the relay chosen for it.</summary>
public sealed record Assignment(string TypeId, string Position, bool Critical, RelayEvaluation? Relay);

/// <summary>
/// Reads every session under the results folder, evaluates each relay from its most recent complete run,
/// ranks the relays of each type across both units, and picks the set for the 5440B: the best relays go
/// to the critical (oven, low-level) positions first.
/// </summary>
public sealed class Ranking(AppSettings settings, RelayCatalog catalog)
{
    public List<RelayEvaluation> Evaluations { get; } = [];
    public List<Assignment> Assignments { get; } = [];
    public List<string> Warnings { get; } = [];

    private sealed record RunInfo(string Session, DateTime Time, string Unit, string Designator, string TypeId,
        string Status, double PullIn, double DropOut, double CoilOhms);

    public void Build(string resultsRoot)
    {
        Evaluations.Clear(); Assignments.Clear(); Warnings.Clear();
        if (!Directory.Exists(resultsRoot)) { Warnings.Add($"No results folder yet: {resultsRoot}"); return; }

        var runs = new List<RunInfo>();
        var rows = new List<Row>();
        foreach (var dir in Directory.GetDirectories(resultsRoot).OrderBy(d => d, StringComparer.Ordinal))
        {
            var rf = Path.Combine(dir, ResultFiles.RelaysFile);
            var mf = Path.Combine(dir, ResultFiles.MeasurementsFile);
            if (!File.Exists(rf) || !File.Exists(mf)) continue;
            runs.AddRange(ReadRuns(rf));
            rows.AddRange(ReadRows(mf));
        }

        // Latest complete run per relay (Unit:Designator).
        var latest = runs.Where(r => r.Status == "Complete")
            .GroupBy(r => $"{r.Unit}:{r.Designator}".ToUpperInvariant())
            .Select(g => g.OrderBy(r => r.Time).Last());
        foreach (var run in latest)
        {
            var mine = rows.Where(r => r.Session == run.Session &&
                                       r.Unit.Equals(run.Unit, StringComparison.OrdinalIgnoreCase) &&
                                       r.Designator.Equals(run.Designator, StringComparison.OrdinalIgnoreCase)).ToList();
            if (mine.Count == 0) continue;
            Evaluations.Add(RelayEvaluation.From(mine, catalog.Find(run.TypeId), settings, run.PullIn, run.DropOut, run.CoilOhms));
        }

        var incomplete = runs.Where(r => r.Status != "Complete")
            .Select(r => $"{r.Unit}:{r.Designator}").Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(l => !Evaluations.Any(e => e.Label.Equals(l, StringComparison.OrdinalIgnoreCase))).ToList();
        if (incomplete.Count > 0) Warnings.Add($"No complete run yet for: {string.Join(", ", incomplete)}");

        Assign();
    }

    private void Assign()
    {
        foreach (var type in catalog.Types)
        {
            var ranked = Evaluations.Where(e => e.TypeId.Equals(type.Id, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Score(settings)).ToList();
            var passing = new Queue<RelayEvaluation>(ranked.Where(e => e.Pass));
            // Critical positions first, so they get the lowest-scoring (best) relays.
            foreach (var pos in type.Positions.OrderByDescending(p => p.Critical))
                Assignments.Add(new Assignment(type.Id, pos.Ref, pos.Critical, passing.Count > 0 ? passing.Dequeue() : null));

            var shortBy = type.Positions.Count - ranked.Count(e => e.Pass);
            if (shortBy > 0)
                Warnings.Add($"{type.Id}: {ranked.Count(e => e.Pass)} passing for {type.Positions.Count} positions — short by {shortBy}" +
                             (ranked.Count < 2 * type.Positions.Count ? $" ({ranked.Count} tested so far)" : ""));
        }
    }

    // ------------------------------------------------------------------ output

    public void Show()
    {
        foreach (var w in Warnings) AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(w)}[/]");
        foreach (var type in catalog.Types)
        {
            var ranked = Evaluations.Where(e => e.TypeId.Equals(type.Id, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Score(settings)).ToList();
            if (ranked.Count == 0) continue;
            var t = new Table().Border(TableBorder.Rounded)
                .Title($"[bold]{Markup.Escape(type.Id)}[/] — {ranked.Count} tested, {type.Positions.Count} positions in the 5440B")
                .AddColumn("#").AddColumn("Relay").AddColumn(new TableColumn("Worst max").RightAligned())
                .AddColumn(new TableColumn("Worst spread").RightAligned()).AddColumn(new TableColumn("Worst EMF").RightAligned())
                .AddColumn(new TableColumn("Pull-in").RightAligned()).AddColumn("Result").AddColumn("Goes to");
            var i = 0;
            foreach (var e in ranked)
            {
                var goes = Assignments.FirstOrDefault(a => a.Relay == e);
                t.AddRow(
                    (++i).ToString(Num.Inv),
                    Markup.Escape(e.Label),
                    Tables.Mohm(e.WorstCycleMax),
                    Tables.Mohm(e.WorstSpread),
                    Tables.Uv(e.EmfForRanking) + (double.IsNaN(e.WorstHotEmf) ? " [grey](cold)[/]" : ""),
                    double.IsNaN(e.PullInV) ? "—" : double.IsInfinity(e.PullInV) ? "[red]none[/]" : $"{e.PullInV:0.00} V",
                    e.Pass ? "[green]pass[/]" : $"[red]{Markup.Escape(Shorten(e.Fails))}[/]",
                    goes is null ? "[grey]spare[/]" : $"[bold]{Markup.Escape(goes.Position)}[/]{(goes.Critical ? " ★" : "")}");
            }
            AnsiConsole.Write(t);
        }
        AnsiConsole.MarkupLine("[grey]★ = critical position (oven, low-level sense/divider/reference): gets the lowest-EMF, lowest-R relays.[/]");
    }

    private static string Shorten(List<string> fails) =>
        fails.Count <= 2 ? string.Join("; ", fails) : $"{fails[0]}; +{fails.Count - 1} more";

    /// <summary>Writes ranking.csv and best-set.md to the results folder; returns their paths.</summary>
    public (string RankingCsv, string BestSetMd) Write(string resultsRoot)
    {
        Directory.CreateDirectory(resultsRoot);
        var csv = new StringBuilder();
        csv.AppendLine("RelayType,Rank,Unit,Designator,Session,Score,Pass,WorstMax_ohm,WorstSpread_ohm,WorstAsFound_ohm,WorstHotEmf_V,WorstAnyEmf_V,PullIn_V,DropOut_V,Coil_ohm,AssignedTo,Fails");
        foreach (var type in catalog.Types)
        {
            var ranked = Evaluations.Where(e => e.TypeId.Equals(type.Id, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Score(settings)).ToList();
            for (var i = 0; i < ranked.Count; i++)
            {
                var e = ranked[i];
                var goes = Assignments.FirstOrDefault(a => a.Relay == e)?.Position ?? "";
                csv.AppendLine(string.Join(",",
                    ResultFiles.Csv(type.Id), i + 1, ResultFiles.Csv(e.Unit), ResultFiles.Csv(e.Designator), e.Session,
                    ResultFiles.F(e.Score(settings)), e.Pass ? 1 : 0,
                    ResultFiles.F(e.WorstCycleMax), ResultFiles.F(e.WorstSpread), ResultFiles.F(e.WorstAsFound),
                    ResultFiles.F(e.WorstHotEmf), ResultFiles.F(e.WorstAnyEmf),
                    ResultFiles.F(e.PullInV), ResultFiles.F(e.DropOutV), ResultFiles.F(e.CoilOhms),
                    goes, ResultFiles.Csv(string.Join("; ", e.Fails))));
            }
        }
        var csvPath = Path.Combine(resultsRoot, "ranking.csv");
        File.WriteAllText(csvPath, csv.ToString(), new UTF8Encoding(false));

        var md = new StringBuilder();
        md.AppendLine($"# 5440B relay set — {DateTime.Now:yyyy-MM-dd HH:mm}");
        md.AppendLine();
        md.AppendLine($"Limits: max contact {settings.MaxContactOhms * 1e3:0.#} mΩ, spread {settings.MaxSpreadOhms * 1e3:0.#} mΩ, " +
                      $"hot EMF {settings.MaxThermalEmfV * 1e6:0.#} µV, pull-in ≤ {settings.MaxPullInFraction:P0} of rated. " +
                      $"Test current {settings.TestCurrentA * 1e3:0.###} mA, compliance {settings.ComplianceV * 1e3:0.#} mV.");
        md.AppendLine();
        foreach (var w in Warnings) md.AppendLine($"> {w}");
        if (Warnings.Count > 0) md.AppendLine();
        md.AppendLine("| Type | 5440B position | Critical | Fit relay | Worst max | Worst EMF | Note |");
        md.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var a in Assignments.OrderBy(a => NaturalKey(a.Position), StringComparer.Ordinal))
        {
            var r = a.Relay;
            var note = r is null ? "**no passing relay yet**"
                : r.Unit.Equals(settings.PatientUnit, StringComparison.OrdinalIgnoreCase) && r.Designator.Equals(a.Position, StringComparison.OrdinalIgnoreCase)
                    ? "keep" : "move";
            md.AppendLine($"| {a.TypeId} | {a.Position} | {(a.Critical ? "yes" : "")} | {r?.Label ?? "—"} | " +
                          $"{(r is null ? "—" : Tables.Mohm(r.WorstCycleMax))} | {(r is null ? "—" : Tables.Uv(r.EmfForRanking))} | {note} |");
        }
        var mdPath = Path.Combine(resultsRoot, "best-set.md");
        File.WriteAllText(mdPath, md.ToString(), new UTF8Encoding(false));
        return (csvPath, mdPath);
    }

    /// <summary>"A4K3" → "A0004K0003" so A4K10 sorts after A4K9.</summary>
    private static string NaturalKey(string s) =>
        System.Text.RegularExpressions.Regex.Replace(s, @"\d+", m => m.Value.PadLeft(4, '0'));

    // ------------------------------------------------------------------ CSV readers

    private static IEnumerable<RunInfo> ReadRuns(string path)
    {
        var lines = File.ReadAllLines(path);
        if (lines.Length < 2) yield break;
        var h = Index(ResultFiles.Split(lines[0]));
        foreach (var line in lines.Skip(1).Where(l => l.Length > 0))
        {
            var f = ResultFiles.Split(line);
            DateTime.TryParse(f[h["Timestamp"]], Num.Inv, System.Globalization.DateTimeStyles.None, out var time);
            yield return new RunInfo(f[h["Session"]], time, f[h["Unit"]], f[h["Designator"]], f[h["RelayType"]], f[h["Status"]],
                ResultFiles.ParseField(f[h["PullInV"]]), ResultFiles.ParseField(f[h["DropOutV"]]), ResultFiles.ParseField(f[h["CoilOhms"]]));
        }
    }

    private static IEnumerable<Row> ReadRows(string path)
    {
        var lines = File.ReadAllLines(path);
        if (lines.Length < 2) yield break;
        var h = Index(ResultFiles.Split(lines[0]));
        foreach (var line in lines.Skip(1).Where(l => l.Length > 0))
        {
            var f = ResultFiles.Split(line);
            if (!Enum.TryParse<Side>(f[h["Side"]], out var side) || !Enum.TryParse<Phase>(f[h["Phase"]], out var phase)) continue;
            yield return new Row(f[h["Session"]], f[h["Unit"]], f[h["Designator"]], f[h["RelayType"]],
                int.Parse(f[h["Pole"]], Num.Inv), side, phase, int.Parse(f[h["Cycle"]], Num.Inv),
                ResultFiles.ParseField(f[h["R_ohm"]]), ResultFiles.ParseField(f[h["Emf_V"]]), f[h["Open"]] == "1");
        }
    }

    private static Dictionary<string, int> Index(List<string> header) =>
        header.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i, StringComparer.OrdinalIgnoreCase);
}
