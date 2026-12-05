using System.Diagnostics;
using RelaySorter5440.Infrastructure;
using RelaySorter5440.Model;
using RelaySorter5440.Reports;
using RelaySorter5440.Ui;
using Spectre.Console;

namespace RelaySorter5440.Procedures;

public enum Plan
{
    /// <summary>As-found (before any actuation), hot thermal EMF, exercise, pull-in/drop-out, cycling.</summary>
    Full,
    /// <summary>Exercise, pull-in/drop-out and cycling only (no as-found, no hot EMF): fewer lead moves.</summary>
    Quick,
}

/// <summary>
/// Tests one relay in the jig. Lead convention (see docs/hookups):
///   RED pair   = red lead (2401 HI, force) + yellow lead (3458A HI, sense), always on the pole's COM posts.
///   BLACK pair = black lead (2401 LO, force) + blue lead (3458A LO, sense), on the NC or NO posts being measured.
/// Each jig pin has an F post (force lead) and an S post (sense lead).
/// The phases are ordered so the as-found readings come before the coil has ever been energised and so
/// that most moves only shift the BLACK pair.
/// </summary>
public sealed class RelayTest(Bench bench, ResultFiles files)
{
    private readonly Operator _op = bench.Op;
    private readonly List<Row> _rows = [];
    private RelayUnderTest _relay = null!;
    private RelayRun _run = null!;
    private int _pole;          // where the leads are now (0 = unknown)
    private Side _side;
    private readonly Stopwatch _coilTimer = new();

    public RelayEvaluation? Evaluation { get; private set; }

    public void Run(RelayUnderTest relay, Plan plan)
    {
        _relay = relay;
        _rows.Clear();
        _pole = 0;
        _run = new RelayRun { Relay = relay, Plan = plan.ToString(), LeadOffsetV = bench.LeadOffsetV };
        var s = bench.Settings;
        var type = relay.Type;
        bench.CoilVolts = type.CoilVolts;

        _op.Heading($"{relay.Label}  {type.Id}  ({plan} plan, {type.ContactPaths} contact paths)");
        try
        {
            bench.SafeOff();
            bench.Smu.SetCurrent(0);
            bench.Smu.Output(true);

            _op.Hookup(
                $"[bold]Coil supply OFF.[/] Plug [bold]{Markup.Escape(relay.Label)}[/] ({Markup.Escape(type.Description)}) into the jig socket.\n" +
                $"Green coil leads from DP832 CH{bench.Supply.Channel}: [green]+[/] to the orange coil post, [green]−[/] to the black coil post. Handle the relay by the case and don't press the armature: " +
                (plan == Plan.Full ? "the first readings are as-found." : "this run starts by exercising it."));
            bench.Observer.RelayInserted(relay.Label, type);

            if (plan == Plan.Full)
            {
                if (type.HasNc) AsFoundNc();
                FirstCloseAndAsFoundNo();
                HotEmf();
                bench.Coil(false);
                _coilTimer.Reset();
            }

            Exercise();
            PullInDropOut();
            Cycling();

            bench.Coil(false, 0);
            _run.Status = "Complete";
        }
        catch (RelaySkippedException)
        {
            _run.Status = "Skipped";
            _run.Notes.Add("skipped by operator");
            _op.Warn($"{relay.Label} skipped; what was measured is kept.");
        }
        catch (QuitRequestedException)
        {
            _run.Status = "Aborted";
            _run.Notes.Add("operator quit");
            throw;
        }
        catch (Exception ex)
        {
            _run.Status = "Error";
            _run.Notes.Add(ex.Message);
            _op.Error(ex.Message);
        }
        finally
        {
            bench.SafeOff();
            files.AddRun(_run);
            if (_rows.Count > 0)
            {
                Evaluation = RelayEvaluation.From(_rows, type, s, _run.PullInV, _run.DropOutV, _run.CoilOhms);
                Tables.ShowRelay(Evaluation, s, _run);
            }
            _op.Info("Coil supply and 2401 are OFF. Remove the relay from the jig and put it back in its labelled place.");
            bench.Observer.LeadsOff();
        }
    }

    // ------------------------------------------------------------------ phases

    private void AsFoundNc()
    {
        _op.Info("As-found, normally-closed contacts (coil never energised).");
        for (var p = 1; p <= _relay.Type.Poles; p++)
        {
            MoveLeads(p, Side.NC);
            Measure(p, Side.NC, Phase.AsFound, 0, bench.Settings.ReadingsPerPolarity, bench.Settings.Nplc);
        }
    }

    private void FirstCloseAndAsFoundNo()
    {
        var t = _relay.Type;
        _op.Info("First closure: energising the coil. As-found, normally-open contacts.");
        // Leads are on the last pole's NC (or nowhere for a Form A): walk the NO contacts back down from there.
        var startPole = _pole == 0 ? t.Poles : _pole;
        MoveLeads(startPole, Side.NO);
        bench.Coil(true);
        _coilTimer.Restart();
        ReadCoilSupply();
        foreach (var p in Descending(startPole, t.Poles))
        {
            MoveLeads(p, Side.NO);
            Measure(p, Side.NO, Phase.AsFound, 0, bench.Settings.ReadingsPerPolarity, bench.Settings.Nplc);
        }
    }

    private void HotEmf()
    {
        var s = bench.Settings;
        var remaining = TimeSpan.FromSeconds(s.ThermalSettleSeconds) - TimeSpan.FromSeconds(_coilTimer.Elapsed.TotalSeconds * _op.TimeScale);
        if (remaining > TimeSpan.Zero)
            _op.Countdown("Coil warming up for the thermal EMF readings (Enter to cut short)", remaining);
        _op.Info($"Hot readings: coil on {_coilTimer.Elapsed.TotalSeconds * _op.TimeScale:0} s, NPLC {s.ThermalNplc}.");
        var order = _pole == 1 ? Enumerable.Range(1, _relay.Type.Poles) : Enumerable.Range(1, _relay.Type.Poles).Reverse();
        foreach (var p in order)
        {
            MoveLeads(p, Side.NO);
            Measure(p, Side.NO, Phase.Hot, 0, s.ReadingsPerPolarity, s.ThermalNplc);
        }
    }

    private void Exercise()
    {
        var s = bench.Settings;
        if (s.ExerciseCycles <= 0) return;
        _op.Info($"Exercising: {s.ExerciseCycles} on/off cycles ({s.ExerciseOnMs} ms on, {s.ExerciseOffMs} ms off), no current in the contacts.");
        bench.Smu.SetCurrent(0);
        var first = double.IsNaN(_run.CoilA);
        void One(int i)
        {
            bench.Coil(true, s.ExerciseOnMs);
            if (first) { ReadCoilSupply(); first = false; }
            bench.Coil(false, s.ExerciseOffMs);
        }
        if (Operator.CanAnimate && !_op.AutoAnswer)
        {
            AnsiConsole.Progress().Start(ctx =>
            {
                var task = ctx.AddTask("Exercising", maxValue: s.ExerciseCycles);
                for (var i = 0; i < s.ExerciseCycles; i++) { One(i); task.Increment(1); }
            });
        }
        else
        {
            for (var i = 0; i < s.ExerciseCycles; i++) One(i);
        }
        _run.ExerciseCycles = s.ExerciseCycles;
    }

    /// <summary>Ramps the coil up until a NO contact makes, then down until it breaks.</summary>
    private void PullInDropOut()
    {
        var s = bench.Settings;
        var rated = _relay.Type.CoilVolts;
        var pole = _pole == 0 ? _relay.Type.Poles : _pole;
        MoveLeads(pole, Side.NO);
        _op.Info($"Pull-in / drop-out on pole {pole} NO: coil ramped in {s.PullInStepV * 1000:0} mV steps.");

        var top = Math.Min(1.2 * rated, s.CoilOvpV - 0.2);
        try
        {
            bench.CoilVoltage(0);
            _op.Wait(300);
            double pullIn = double.PositiveInfinity;
            for (var v = s.PullInStepV; v <= top + 1e-9; v += s.PullInStepV)
            {
                bench.CoilVoltage(v);
                _op.Wait(s.PullInDwellMs);
                if (bench.QuickCheck().Closed) { pullIn = v; break; }
            }
            _run.PullInV = pullIn;
            if (double.IsPositiveInfinity(pullIn))
            {
                _op.Bad($"Did not pull in by {top:0.00} V.");
                return;
            }
            double dropOut = 0;
            for (var v = pullIn; v >= -1e-9; v -= s.PullInStepV)
            {
                bench.CoilVoltage(Math.Max(v, 0));
                _op.Wait(s.PullInDwellMs);
                if (!bench.QuickCheck().Closed) { dropOut = Math.Max(v, 0); break; }
            }
            _run.DropOutV = dropOut;
            var line = $"Pull-in {pullIn:0.00} V ({pullIn / rated:P0} of rated), drop-out {dropOut:0.00} V.";
            if (pullIn > s.MaxPullInFraction * rated) _op.Bad(line); else _op.Good(line);
        }
        finally
        {
            bench.Coil(false);
        }
    }

    private void Cycling()
    {
        var s = bench.Settings;
        var t = _relay.Type;
        _op.Info($"Repeatability: {s.CyclesPerContact} closures per contact, NPLC {s.Nplc}.");
        // Start where the leads are and snake through the poles so most moves are the BLACK pair only.
        var startPole = _pole == 0 ? t.Poles : _pole;
        var startSide = _pole == 0 ? Side.NO : _side;
        var poles = Descending(startPole, t.Poles).ToList();
        var side = startSide;
        foreach (var p in poles)
        {
            var sides = t.HasNc ? (side == Side.NO ? new[] { Side.NO, Side.NC } : [Side.NC, Side.NO]) : [Side.NO];
            foreach (var sd in sides)
            {
                MoveLeads(p, sd);
                CycleContact(p, sd);
            }
            side = sides[^1];
        }
    }

    private void CycleContact(int pole, Side side)
    {
        var s = bench.Settings;
        var made = new List<double>();
        var opens = 0;
        for (var k = 1; k <= s.CyclesPerContact; k++)
        {
            // Break, then make: the contact under test is freshly closed for every reading.
            var makeWithCoilOn = side == Side.NO;
            bench.Coil(!makeWithCoilOn);
            bench.Coil(makeWithCoilOn);
            var r = Measure(pole, side, Phase.Cycle, k, s.CycleReadingsPerPolarity, s.Nplc, quiet: true);
            if (r.Open) opens++; else made.Add(r.Ohms);
        }
        bench.Coil(false, 0);
        made.Sort();
        var med = made.Count > 0 ? made[made.Count / 2] : double.NaN;
        var max = made.Count > 0 ? made[^1] : double.NaN;
        var min = made.Count > 0 ? made[0] : double.NaN;
        var bad = opens > 0 || max > s.MaxContactOhms || max - min > s.MaxSpreadOhms;
        var text = $"  pole {pole} {side}  {s.CyclesPerContact} closures: median {Mohm(med)}, min {Mohm(min)}, max {Mohm(max)}" +
                   (opens > 0 ? $", OPEN {opens}x" : "");
        if (bad) _op.Bad(text); else _op.Good(text);
    }

    // ------------------------------------------------------------------ helpers

    private ContactReading Measure(int pole, Side side, Phase phase, int cycle, int perPolarity, double nplc, bool quiet = false)
    {
        var r = bench.MeasureContact(perPolarity, nplc);
        var coilSeconds = bench.CoilOn ? _coilTimer.Elapsed.TotalSeconds * _op.TimeScale : 0;
        files.AddReading(_relay, pole, side, phase, cycle, bench.CoilOn, coilSeconds, r);
        _rows.Add(new Row(files.SessionId, _relay.Unit, _relay.Designator, _relay.Type.Id, pole, side, phase, cycle,
            r.Ohms, r.EmfV, r.Open));
        if (!quiet)
        {
            var s = bench.Settings;
            var text = r.Open
                ? $"  pole {pole} {side}  {phase,-8} OPEN (2401 at compliance)"
                : $"  pole {pole} {side}  {phase,-8} R = {Mohm(r.Ohms)}   EMF = {r.EmfV * 1e6:+0.000;-0.000} µV";
            var bad = r.Open || r.Ohms > s.MaxContactOhms || (phase == Phase.Hot && Math.Abs(r.EmfV) > s.MaxThermalEmfV);
            if (bad) _op.Bad(text); else _op.Info(text);
        }
        return r;
    }

    private void ReadCoilSupply()
    {
        try
        {
            _op.Wait(300);
            var (v, a) = bench.ReadCoil();
            _run.CoilV = v;
            _run.CoilA = a;
            _op.Dim($"  Coil: {v:0.000} V, {a * 1000:0.0} mA ({(a > 1e-4 ? v / a : double.NaN):0.0} Ω)");
            if (a < 0.002) _op.Warn("Coil current is under 2 mA: check the coil leads (or an open coil).");
        }
        catch (Exception ex) { _run.Notes.Add($"coil read failed: {ex.Message}"); }
    }

    /// <summary>Asks the operator to move the leads, describing only what changes.</summary>
    private void MoveLeads(int pole, Side side)
    {
        if (_pole == pole && _side == side) return;
        var t = _relay.Type;
        string text;
        if (_pole == pole)
        {
            text = $"Move the [bold]BLACK pair[/] to [bold]pole {pole} {side}[/]{Markup.Escape(t.FarPinText(pole, side))}: black lead on the F post, blue lead on the S post.\n" +
                   $"[grey]RED pair stays on pole {pole} COM. Coil is {(bench.CoilOn ? "ON" : "off")}.[/]";
        }
        else
        {
            text = $"[bold red]RED pair[/] on [bold]pole {pole} COM[/]{Markup.Escape(t.ComPinText(pole))}: red lead on the F post, yellow lead on the S post.\n" +
                   $"[bold]BLACK pair[/] on [bold]pole {pole} {side}[/]{Markup.Escape(t.FarPinText(pole, side))}: black lead on the F post, blue lead on the S post.\n" +
                   $"[grey]Coil is {(bench.CoilOn ? "ON" : "off")}.[/]";
        }
        _op.Hookup(text);
        bench.Observer.LeadsOn(pole, side);
        _pole = pole;
        _side = side;
    }

    /// <summary>start, start−1, …, 1, then the poles above start (start+1 … poles).</summary>
    private static IEnumerable<int> Descending(int start, int poles)
    {
        for (var p = start; p >= 1; p--) yield return p;
        for (var p = start + 1; p <= poles; p++) yield return p;
    }

    public static string Mohm(double ohms) =>
        double.IsNaN(ohms) ? "—" : double.IsInfinity(ohms) ? "open" : $"{ohms * 1000:0.000} mΩ";
}
