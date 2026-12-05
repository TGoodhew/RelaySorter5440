using RelaySorter5440.Procedures;
using RelaySorter5440.Session;
using Spectre.Console;

namespace RelaySorter5440.Reports;

public static class Tables
{
    public static string Mohm(double v) => RelayTest.Mohm(v);

    public static string Uv(double v) => double.IsNaN(v) ? "—" : $"{v * 1e6:+0.00;-0.00} µV";

    public static void ShowRelay(RelayEvaluation ev, AppSettings s, RelayRun? run = null)
    {
        var t = new Table().Border(TableBorder.Rounded)
            .Title($"[bold]{Markup.Escape(ev.Label)}[/]  {Markup.Escape(ev.TypeId)}" + (run is null ? "" : $"  [grey]{run.Status}[/]"))
            .AddColumn("Contact").AddColumn(new TableColumn("As-found").RightAligned())
            .AddColumn(new TableColumn("Median").RightAligned()).AddColumn(new TableColumn("Max").RightAligned())
            .AddColumn(new TableColumn("Spread").RightAligned()).AddColumn(new TableColumn("Hot EMF").RightAligned())
            .AddColumn("Result");
        foreach (var c in ev.Contacts)
        {
            t.AddRow(
                c.Name,
                Col(Mohm(c.AsFoundOhms), c.AsFoundOhms > s.MaxContactOhms, "yellow"),
                Mohm(c.CycleMedian),
                Col(Mohm(c.CycleMax), c.CycleMax > s.MaxContactOhms),
                Col(Mohm(c.Spread), c.Spread > s.MaxSpreadOhms),
                Col(Uv(c.HotEmfV), Math.Abs(c.HotEmfV) > s.MaxThermalEmfV),
                c.Fails.Count == 0 ? "[green]ok[/]" : $"[red]{Markup.Escape(string.Join(", ", c.Fails))}[/]");
        }
        AnsiConsole.Write(t);
        var coil = double.IsNaN(ev.CoilOhms) ? "" : $"coil {ev.CoilOhms:0.0} Ω, ";
        var pull = double.IsPositiveInfinity(ev.PullInV) ? "did not pull in"
            : double.IsNaN(ev.PullInV) ? "pull-in not measured" : $"pull-in {ev.PullInV:0.00} V, drop-out {ev.DropOutV:0.00} V";
        AnsiConsole.MarkupLine($"  [grey]{Markup.Escape(coil + pull)}[/]");
        AnsiConsole.MarkupLine(ev.Pass
            ? "  [green bold]PASS[/] (against the limits in Settings)"
            : $"  [red bold]FAIL[/]: {Markup.Escape(string.Join("; ", ev.Fails.Where(f => !f.Contains(": ")).DefaultIfEmpty($"{ev.Fails.Count} contact problem(s)")))}");
        AnsiConsole.MarkupLine("  [grey](As-found above the limit is not itself a fail: films that clear with exercise are what you're looking for.)[/]");
    }

    private static string Col(string text, bool bad, string colour = "red") =>
        bad ? $"[{colour}]{Markup.Escape(text)}[/]" : Markup.Escape(text);
}
