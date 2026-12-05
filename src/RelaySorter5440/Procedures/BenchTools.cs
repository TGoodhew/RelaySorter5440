using RelaySorter5440.Model;
using RelaySorter5440.Ui;
using Spectre.Console;

namespace RelaySorter5440.Procedures;

/// <summary>The lead zero and the live probe.</summary>
public static class BenchTools
{
    /// <summary>Lead/meter thermal offset with all four clips on the copper shorting bar.</summary>
    public static void Zero(Bench bench)
    {
        var op = bench.Op;
        op.Heading("Lead zero (thermal offset of leads + meter)");
        op.Hookup("Clip [bold]all four[/] leads to the [bold]ZERO bar[/] posts, left to right: red (F), yellow (S), blue (S), black (F).\n" +
                  "Leave it ~2 minutes after handling the clips so the junctions settle.");
        bench.Observer.LeadsOnZeroBar();
        bench.Smu.SetCurrent(0);
        bench.Smu.Output(true);
        try
        {
            var (offset, shortOhms) = bench.MeasureLeadZero();
            bench.LeadOffsetV = offset;
            bench.LeadOffsetTime = DateTime.Now;
            op.Good($"Lead offset {offset * 1e6:+0.000;-0.000} µV (subtracted from every EMF). Bar measures {shortOhms * 1e6:0.0} µΩ by reversal.");
            if (Math.Abs(offset) > 2e-6) op.Warn("Over 2 µV of lead offset: let the clips settle longer, or clean them.");
            if (shortOhms > 0.001) op.Warn("The shorting bar reads over 1 mΩ: the sense and force clips may be crossed or loose.");
        }
        finally
        {
            bench.Smu.Output(false);
            bench.Observer.LeadsOff();
        }
    }

    /// <summary>
    /// Live open/closed display for mapping pins or checking the jig: SPACE toggles the coil, Q leaves.
    /// Uses the 2401 alone (2-wire, includes the leads), so values are only indicative.
    /// </summary>
    public static void Probe(Bench bench, RelayType? type)
    {
        var op = bench.Op;
        op.Heading("Probe: live contact check");
        op.Info("Put the red lead on one post and the black lead on another (the 2401 alone is used here). SPACE toggles the coil, Q quits.");
        if (type is not null) bench.CoilVolts = type.CoilVolts;
        bench.Smu.SetCurrent(0);
        bench.Smu.Output(true);
        try
        {
            if (op.AutoAnswer) return;
            AnsiConsole.Live(new Markup("")).Start(ctx =>
            {
                while (true)
                {
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(true).Key;
                        if (key == ConsoleKey.Q || key == ConsoleKey.Escape) break;
                        if (key == ConsoleKey.Spacebar) bench.Coil(!bench.CoilOn, 100);
                    }
                    var (closed, ohms) = bench.QuickCheck();
                    var coil = bench.CoilOn ? "[yellow]COIL ON [/]" : "[grey]coil off[/]";
                    var state = closed ? $"[green bold]CLOSED[/]  ~{ohms * 1000:0.0} mΩ (2-wire, incl. leads)" : "[red bold]OPEN[/]";
                    ctx.UpdateTarget(new Markup($"{coil}   {state}"));
                    Thread.Sleep(150);
                }
            });
        }
        finally
        {
            bench.SafeOff();
        }
    }
}
