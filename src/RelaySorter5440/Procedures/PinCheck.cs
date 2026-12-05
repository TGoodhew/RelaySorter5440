using RelaySorter5440.Model;
using RelaySorter5440.Ui;
using Spectre.Console;

namespace RelaySorter5440.Procedures;

/// <summary>
/// Checks the pin map in relays.json against a real relay in the jig, or finds it for a type that only lists the
/// frame's pole positions (the AZ431: a 6-pole frame with 4 poles fitted). For each pole position it uses the 2401
/// alone (2-wire, as in Probe) to see COM–NC and COM–NO with the coil off and on. The coil pins are checked first by
/// the coil current. A confirmed map is recorded in relays.json (pinsChecked), with a .bak copy of the old file.
/// </summary>
public sealed class PinCheck(Bench bench, RelayCatalog catalog)
{
    private readonly Operator _op = bench.Op;

    private enum Verdict { Ok, Swapped, Empty, Wrong }

    private sealed record PoleResult(int Position, PolePins Pins, bool? NcOff, bool? NcOn, bool NoOff, bool NoOn, Verdict Verdict);

    /// <summary>Runs the check. Returns true when the pin map for the type is confirmed (and recorded, if allowed).</summary>
    public bool Run(RelayType type)
    {
        _op.Heading($"Pin check: {type.Id}");
        var finding = type.Pins is null;
        var candidates = type.Pins ?? type.FramePins;
        if (candidates is null)
        {
            _op.Warn($"{catalog.FilePath} has no pins or framePins for {type.Id}, so there is nothing to check. " +
                     "Map the pins with Probe, then add them to the type's \"pins\" in relays.json.");
            return false;
        }

        ShowMap(type, candidates, finding);
        _op.Info("This check energises the coil. Use a spare relay, or one that has already had its Full test: " +
                 "not one still waiting for its as-found readings.");
        if (!_op.Confirm("Carry on with the pin check?", true)) return false;
        var label = _op.Ask("Which relay is in the jig (for the record, e.g. Donor:A4K1 or spare)?", "spare");

        bench.SafeOff();
        bench.CoilVolts = type.CoilVolts;
        try
        {
            bench.Smu.SetCurrent(0);
            bench.Smu.Output(true);
            var coil = type.CoilPins is { Count: 2 } cp ? $" (pins {cp[0]} and {cp[1]})" : "";
            _op.Hookup(
                $"[bold]Coil supply OFF.[/] Plug the relay ({Markup.Escape(type.Description)}) into the jig socket.\n" +
                $"Green coil leads from DP832 CH{bench.Supply.Channel} to the orange and black coil posts{Markup.Escape(coil)}.\n" +
                "Only the 2401's [bold]red[/] and [bold]black[/] leads are used here: leave the yellow and blue sense leads off.");
            bench.Observer.RelayInserted($"pincheck:{label}", type);

            var coilOk = CheckCoil(type);
            var results = new List<PoleResult>();
            for (var i = 0; i < candidates.Count; i++)
                results.Add(CheckPosition(type, i + 1, candidates[i], finding));
            bench.Coil(false, 0);

            ShowResults(type, results, finding);
            return Decide(type, results, coilOk, finding, label);
        }
        catch (RelaySkippedException)
        {
            _op.Warn("Pin check skipped: relays.json not changed.");
            return false;
        }
        finally
        {
            bench.SafeOff();
            bench.Observer.LeadsOff();
        }
    }

    // ------------------------------------------------------------------ steps

    private void ShowMap(RelayType type, List<PolePins> map, bool finding)
    {
        var t = new Table().Border(TableBorder.Rounded)
            .AddColumn(finding ? "Frame position" : "Pole").AddColumn("COM").AddColumn("NC").AddColumn("NO");
        for (var i = 0; i < map.Count; i++)
            t.AddRow(finding ? $"P{i + 1}" : $"{i + 1}", Markup.Escape(map[i].Com), Markup.Escape(type.HasNc ? map[i].Nc : "—"), Markup.Escape(map[i].No));
        _op.Info($"What {catalog.FilePath} says for {type.Id}:");
        _op.Show(t);
        _op.Info($"Coil pins: {(type.CoilPins is { Count: > 0 } c ? string.Join(" and ", c) : "not listed")}.");
        if (finding)
            _op.Info($"relays.json lists the {map.Count} pole positions of the frame, and a {type.Id} has {type.Poles} poles. " +
                     "This check finds which positions are fitted and offers to save them as the pin map.");
        else
            _op.Info(type.PinsChecked is { Length: > 0 } when
                ? $"This map was last confirmed on a relay: {when}."
                : "This map is from the datasheet and hasn't been confirmed on a relay yet.");
    }

    private bool CheckCoil(RelayType type)
    {
        bench.Coil(true);
        _op.Wait(300);
        var (v, a) = bench.ReadCoil();
        bench.Coil(false);
        var pins = type.CoilPins is { Count: 2 } cp ? $"pins {cp[0]} and {cp[1]}" : "the coil pins";
        var text = $"Coil: {v:0.000} V, {a * 1000:0.0} mA ({(a > 1e-4 ? v / a : double.NaN):0.0} Ω).";
        if (a < 0.002)
        {
            _op.Bad($"{text} No coil current: the coil isn't on {pins}, it's open, or a coil lead is off its post.");
            return false;
        }
        if (a >= 0.9 * bench.Settings.CoilCurrentLimitA)
        {
            _op.Bad($"{text} At the supply's current limit: a short, or a diode across the coil connected the wrong way round. " +
                    "Check the coil with a DMM's diode test.");
            return false;
        }
        _op.Good($"{text} The coil is on {pins}.");
        return true;
    }

    private PoleResult CheckPosition(RelayType type, int position, PolePins pins, bool finding)
    {
        var where = finding ? $"frame position P{position}" : $"pole {position}";
        bool? ncOff = null, ncOn = null;
        if (type.HasNc)
            (ncOff, ncOn) = OffAndOn(where, pins.Com, pins.Nc, "NC");
        var (noOff, noOn) = OffAndOn(where, pins.Com, pins.No, "NO");

        Verdict verdict;
        var anyClosed = noOff || noOn || ncOff == true || ncOn == true;
        if (!anyClosed) verdict = Verdict.Empty;
        else if (!type.HasNc) verdict = !noOff && noOn ? Verdict.Ok : Verdict.Wrong;
        else if (ncOff == true && ncOn == false && !noOff && noOn) verdict = Verdict.Ok;
        else if (ncOff == false && ncOn == true && noOff && !noOn) verdict = Verdict.Swapped;
        else verdict = Verdict.Wrong;

        var line = $"  {where}: {Describe(verdict)}";
        if (verdict == Verdict.Ok) _op.Good(line);
        else if (verdict == Verdict.Empty && finding) _op.Info(line);
        else _op.Bad(line);
        return new PoleResult(position, pins, ncOff, ncOn, noOff, noOn, verdict);
    }

    /// <summary>Asks for the red lead on COM and the black lead on the other pin, then checks it coil off and coil on.</summary>
    private (bool Off, bool On) OffAndOn(string where, string com, string far, string side)
    {
        _op.Hookup($"{Markup.Escape(where)}: [bold red]red[/] lead on the F post of [bold]pin {Markup.Escape(com)}[/] (COM), " +
                   $"[bold]black[/] lead on the F post of [bold]pin {Markup.Escape(far)}[/] ({side}).");
        bench.Observer.LeadsOnPins(com, far);
        bench.Coil(false);
        var off = bench.QuickCheck().Closed;
        bench.Coil(true);
        var on = bench.QuickCheck().Closed;
        bench.Coil(false);
        _op.Dim($"    COM {com} – {side} {far}: coil off {(off ? "CLOSED" : "open")}, coil on {(on ? "CLOSED" : "open")}");
        return (off, on);
    }

    private void ShowResults(RelayType type, List<PoleResult> results, bool finding)
    {
        var t = new Table().Border(TableBorder.Rounded)
            .AddColumn(finding ? "Frame position" : "Pole").AddColumn("Pins COM / NC / NO");
        if (type.HasNc) t.AddColumn("COM–NC off / on");
        t.AddColumn("COM–NO off / on").AddColumn("Result");
        foreach (var r in results)
        {
            var cells = new List<string>
            {
                finding ? $"P{r.Position}" : $"{r.Position}",
                Markup.Escape($"{r.Pins.Com} / {(type.HasNc ? r.Pins.Nc : "—")} / {r.Pins.No}"),
            };
            if (type.HasNc) cells.Add($"{State(r.NcOff)} / {State(r.NcOn)}");
            cells.Add($"{State(r.NoOff)} / {State(r.NoOn)}");
            var colour = r.Verdict switch { Verdict.Ok => "green", Verdict.Empty when finding => "grey", _ => "red" };
            cells.Add($"[{colour}]{Markup.Escape(Describe(r.Verdict))}[/]");
            t.AddRow(cells.ToArray());
        }
        t.Caption("[grey]Expected: COM–NC closed with the coil off and open with it on; COM–NO the opposite.[/]");
        _op.Show(t);
    }

    private bool Decide(RelayType type, List<PoleResult> results, bool coilOk, bool finding, string label)
    {
        var wrong = results.Where(r => r.Verdict == Verdict.Wrong).ToList();
        var swapped = results.Where(r => r.Verdict == Verdict.Swapped).ToList();
        var empty = results.Where(r => r.Verdict == Verdict.Empty).ToList();
        var fitted = results.Where(r => r.Verdict is Verdict.Ok or Verdict.Swapped).ToList();

        string? problem = null;
        if (!coilOk) problem = "the coil check failed";
        else if (wrong.Count > 0) problem = $"{Positions(wrong, finding)} didn't switch as expected";
        else if (finding && fitted.Count != type.Poles)
            problem = $"{fitted.Count} positions switch, but a {type.Id} has {type.Poles} poles";
        else if (!finding && empty.Count > 0) problem = $"nothing connects at {Positions(empty, finding)}";
        if (problem is not null)
        {
            _op.Bad($"Not confirmed: {problem}. relays.json not changed.");
            _op.Info("Check the relay is fully seated and the leads are on the posts asked for, then run the check again. " +
                     "If it still fails, find the right pins with Probe and correct relays.json by hand.");
            return false;
        }

        // Swapped poles are corrected; in find mode the empty frame positions are dropped.
        var map = fitted.Select(r => r.Verdict == Verdict.Swapped
            ? new PolePins { Com = r.Pins.Com, Nc = r.Pins.No, No = r.Pins.Nc }
            : r.Pins).ToList();
        var changed = finding || swapped.Count > 0;

        if (finding)
            _op.Good($"Fitted: {Positions(fitted, finding)}. Empty: {(empty.Count > 0 ? Positions(empty, finding) : "none")}.");
        if (swapped.Count > 0)
            _op.Warn($"NC and NO are the other way round from relays.json at {Positions(swapped, finding)}.");
        if (!changed)
            _op.Good($"The pin map in relays.json matches this relay.");

        if (changed)
        {
            var t = new Table().Border(TableBorder.Rounded).AddColumn("Pole").AddColumn("COM").AddColumn("NC").AddColumn("NO");
            for (var i = 0; i < map.Count; i++)
                t.AddRow($"{i + 1}", Markup.Escape(map[i].Com), Markup.Escape(map[i].Nc), Markup.Escape(map[i].No));
            t.Title($"[bold]Pin map to save for {Markup.Escape(type.Id)}[/]");
            _op.Show(t);
        }

        var note = $"{DateTime.Now:yyyy-MM-dd} on {label}";
        if (bench.Simulated)
        {
            _op.Dim("Simulation: relays.json not changed.");
            return true;
        }
        var question = changed
            ? $"Save this pin map for {type.Id} to relays.json (marked checked {note})?"
            : $"Record in relays.json that the {type.Id} map was checked {note}?";
        if (!_op.Confirm(question, true))
        {
            _op.Info("relays.json not changed.");
            return !changed;
        }
        Save(type, changed ? map : null, note);
        return true;
    }

    private void Save(RelayType type, List<PolePins>? pins, string note)
    {
        RelayCatalogFile.SavePins(catalog.FilePath, type.Id, pins, note);
        _op.Good($"Saved to {catalog.FilePath} (old copy kept as relays.json.bak).");
        if (RelayCatalogFile.FindSourceCopy(catalog.FilePath) is { } source)
        {
            if (_op.Confirm($"Also update the source copy, {source}, so a rebuild keeps the change?", true))
            {
                RelayCatalogFile.SavePins(source, type.Id, pins, note);
                _op.Good($"Saved to {source}.");
            }
        }
        else
        {
            _op.Info("Copy the change into src/RelaySorter5440/relays.json in the repo too, so a rebuild keeps it.");
        }
        if (pins is not null) type.Pins = pins;
        type.PinsChecked = note;
    }

    // ------------------------------------------------------------------ text

    private static string Describe(Verdict v) => v switch
    {
        Verdict.Ok => "OK",
        Verdict.Swapped => "NC and NO swapped",
        Verdict.Empty => "nothing connected (empty position, or wrong pins)",
        _ => "doesn't switch as expected (wrong pins, a dead contact, or a lead off its post)",
    };

    private static string State(bool? closed) => closed switch { true => "CLOSED", false => "open", null => "—" };

    /// <summary>Frame positions are the board's rows (P1-P6); a relay's own poles are "pole n", which needn't be row Pn.</summary>
    private static string Positions(IEnumerable<PoleResult> rs, bool finding) =>
        string.Join(", ", rs.Select(r => finding ? $"P{r.Position}" : $"pole {r.Position}"));
}
