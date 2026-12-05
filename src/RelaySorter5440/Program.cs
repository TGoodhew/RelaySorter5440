using System.Reflection;
using RelaySorter5440.Infrastructure;
using RelaySorter5440.Instruments;
using RelaySorter5440.Instruments.Simulation;
using RelaySorter5440.Model;
using RelaySorter5440.Procedures;
using RelaySorter5440.Reports;
using RelaySorter5440.Session;
using RelaySorter5440.Ui;
using Spectre.Console;

namespace RelaySorter5440;

public static class Program
{
    private const string Usage = """
        RelaySorter5440 — tests Fluke 5440 relays out of circuit and picks the best set for the 5440B.

          --simulate         no instruments: a simulated bench (for trying the workflow)
          --auto             with --simulate: answer every prompt and run a short scripted session
          --traffic          echo every GPIB/LAN command and reply to the screen
          --settings <path>  settings file (default %LOCALAPPDATA%\RelaySorter5440\settings.json)
          --results <path>   results folder (default .\results in the repo)
          --rank             just rebuild the ranking from the results folder and exit
        """;

    public static int Main(string[] args)
    {
        if (args.Contains("--help") || args.Contains("-h") || args.Contains("/?")) { Console.WriteLine(Usage); return 0; }
        if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 160; // log-friendly width when piped to a file
        var simulate = args.Contains("--simulate");
        var auto = simulate && args.Contains("--auto");
        var settingsPath = Value(args, "--settings") ?? AppSettings.DefaultPath;
        var settings = AppSettings.Load(settingsPath);
        if (args.Contains("--traffic")) settings.ShowTraffic = true;
        if (Value(args, "--results") is { } rr) settings.ResultsRoot = rr;
        var catalog = RelayCatalog.Load(RelayCatalog.DefaultPath);
        var resultsRoot = settings.ResolveResultsRoot();

        AnsiConsole.Write(new FigletText("Relay Sorter").Color(Color.Yellow));
        AnsiConsole.MarkupLine($"[grey]Fluke 5440 relay tester · 3458A + 2401 + DP832 · v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}" +
                               (simulate ? " · [yellow]SIMULATION[/]" : "") + "[/]");

        if (args.Contains("--rank"))
        {
            RankAndWrite(settings, catalog, resultsRoot, new Operator(new SessionLog()));
            return 0;
        }

        using var log = new SessionLog { ShowTraffic = settings.ShowTraffic };
        var op = new Operator(log) { AutoAnswer = auto, TimeScale = simulate ? 60 : 1 };

        if (!auto) EditSettings(settings, op, settingsPath);
        var files = new ResultFiles(resultsRoot);
        log.Open(Path.Combine(files.Folder, "session.log"));
        File.WriteAllText(Path.Combine(files.Folder, "settings.json"), System.Text.Json.JsonSerializer.Serialize(settings, AppSettings.Json));
        op.Dim($"Session folder: {files.Folder}");

        Bench bench;
        try { bench = Connect(settings, simulate, op, log); }
        catch (Exception ex)
        {
            op.Error($"Could not set up the instruments: {ex.Message}");
            return 2;
        }

        using (bench)
        {
            Console.CancelKeyPress += (_, e) =>
            {
                bench.SafeOff();
                AnsiConsole.MarkupLine("[yellow]Ctrl+C: coil supply and 2401 output switched off.[/]");
            };

            try
            {
                if (auto) AutoScript(bench, files, catalog, settings, resultsRoot);
                else Menu(bench, files, catalog, settings, settingsPath, resultsRoot);
            }
            catch (QuitRequestedException) { op.Info("Quit."); }
            finally { bench.SafeOff(); }
        }
        AnsiConsole.MarkupLine($"[grey]Results: {Markup.Escape(files.Folder)}[/]");
        return 0;
    }

    private static string? Value(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    // ------------------------------------------------------------------ instruments

    private static Bench Connect(AppSettings s, bool simulate, Operator op, SessionLog log)
    {
        op.Heading("Instruments");
        IVisaSession dmmIo, smuIo, supIo;
        IBenchObserver observer;
        if (simulate)
        {
            var sim = new SimBench { SimTimeScale = op.TimeScale };
            observer = sim;
            dmmIo = new Sim3458a(sim, s.DmmResource);
            smuIo = new Sim2401(sim, s.SmuResource);
            supIo = new SimDp832(sim, s.SupplyResource, s.CoilChannel);
        }
        else
        {
            observer = new NullBenchObserver();
            dmmIo = new NiVisaSession(s.DmmResource, "3458A");
            smuIo = new NiVisaSession(s.SmuResource, "2401");
            supIo = new NiVisaSession(s.SupplyResource, "DP832");
        }
        dmmIo = new LoggedSession(dmmIo, log);
        smuIo = new LoggedSession(smuIo, log);
        supIo = new LoggedSession(supIo, log);

        var dmm = new Hp3458a(dmmIo);
        var smu = new Keithley2401(smuIo);
        var sup = new RigolDp832(supIo, s.CoilChannel);

        // The GPIB bus has an HP 37204A extender, so every address answers: check each is what we expect.
        var dmmId = dmm.Id();
        CheckIdentity(op, "3458A", s.DmmResource, dmmId, dmmId.Contains("3458"));
        var smuId = smu.Id();
        CheckIdentity(op, "Keithley 2401", s.SmuResource, smuId, smuId.Contains("2401") || smuId.Contains("MODEL 24"));
        var supId = sup.Id();
        CheckIdentity(op, "Rigol DP832", s.SupplyResource, supId, supId.Contains("DP8"));

        // Supply first, so the coil is definitely off before anything else happens.
        sup.Initialise(0, s.CoilCurrentLimitA, s.CoilOvpV);

        var (errors, aux) = dmm.Initialise();
        if (errors.Count > 0 || aux != 0)
            op.Warn($"3458A errors at start-up: {string.Join("; ", errors)}{(aux != 0 ? $"; AUXERR? {aux}" : "")}. " +
                    "This app never sends CAL/ACAL/SCAL/SECURE, so a cal-RAM warning (error 114) doesn't stop it.");

        smu.Initialise(s.ComplianceV, s.SmuTerminals);
        smu.SetRangeFor(s.TestCurrentA);
        if (Math.Abs(smu.ComplianceV - s.ComplianceV) > 1e-6)
            op.Warn($"2401 set its compliance to {smu.ComplianceV * 1e3:0.###} mV (asked for {s.ComplianceV * 1e3:0.###} mV).");
        foreach (var e in smu.ReadErrors()) op.Warn($"2401: {e}");

        op.Good($"Ready: 3458A DCV 100 mV; 2401 {s.TestCurrentA * 1e3:0.###} mA at ≤{smu.ComplianceV * 1e3:0.###} mV; " +
                $"DP832 CH{s.CoilChannel} coil supply (limit {s.CoilCurrentLimitA:0.###} A, OVP {s.CoilOvpV:0.#} V), output OFF.");
        return new Bench(s, dmm, smu, sup, observer, op) { Simulated = simulate };
    }

    private static void CheckIdentity(Operator op, string expected, string resource, string id, bool ok)
    {
        if (ok) { op.Good($"{expected} at {resource}: {id}"); return; }
        op.Warn($"{resource} answered '{id}', which doesn't look like a {expected}.");
        if (!op.Confirm($"Use {resource} as the {expected} anyway?", false))
            throw new InvalidOperationException($"wrong instrument at {resource}");
    }

    // ------------------------------------------------------------------ menu

    private enum MenuItem { TestFull, TestQuick, Zero, Probe, PinCheck, Rank, Settings, Quit }

    private static void Menu(Bench bench, ResultFiles files, RelayCatalog catalog, AppSettings s, string settingsPath, string resultsRoot)
    {
        var op = bench.Op;
        var pinCheckOffered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            AnsiConsole.WriteLine();
            var zero = double.IsNaN(bench.LeadOffsetV) ? "[yellow]not done[/]" :
                $"{bench.LeadOffsetV * 1e6:+0.000;-0.000} µV at {bench.LeadOffsetTime:HH:mm}";
            AnsiConsole.MarkupLine($"[grey]Lead zero: {zero}[/]");
            var item = op.Choose("What next?", Enum.GetValues<MenuItem>(), m => m switch
            {
                MenuItem.TestFull => "Test a relay — Full (as-found, hot EMF, exercise, pull-in, cycling)",
                MenuItem.TestQuick => "Test a relay — Quick (exercise, pull-in, cycling)",
                MenuItem.Zero => "Lead zero (copper shorting bar)",
                MenuItem.Probe => "Probe (live open/closed, map pins)",
                MenuItem.PinCheck => "Check pin map (confirm relays.json against a relay)",
                MenuItem.Rank => "Ranking and best set for the 5440B",
                MenuItem.Settings => "Show settings (limits, timing)",
                _ => "Quit",
            });
            try
            {
                switch (item)
                {
                    case MenuItem.TestFull:
                    case MenuItem.TestQuick:
                        var plan = item == MenuItem.TestFull ? Plan.Full : Plan.Quick;
                        var relay = PickRelay(op, catalog, s);
                        if (relay is null) break;
                        OfferPinCheck(bench, catalog, relay.Type, pinCheckOffered);
                        if (plan == Plan.Full && (double.IsNaN(bench.LeadOffsetV) || DateTime.Now - bench.LeadOffsetTime > TimeSpan.FromHours(2)))
                        {
                            if (op.Confirm("The EMF readings need a recent lead zero. Do it now?")) BenchTools.Zero(bench);
                        }
                        new RelayTest(bench, files).Run(relay, plan);
                        break;
                    case MenuItem.Zero: BenchTools.Zero(bench); break;
                    case MenuItem.Probe:
                        var t = op.Choose("Coil voltage for which relay type?", catalog.Types, x => $"{x.Id} ({x.CoilVolts} V)");
                        BenchTools.Probe(bench, t);
                        break;
                    case MenuItem.PinCheck:
                        var pt = op.Choose("Check the pin map of which relay type?", catalog.Types, PinMapLabel);
                        new PinCheck(bench, catalog).Run(pt);
                        break;
                    case MenuItem.Rank: RankAndWrite(s, catalog, resultsRoot, op); break;
                    case MenuItem.Settings: ShowSettings(s, settingsPath); break;
                    case MenuItem.Quit: return;
                }
            }
            catch (RelaySkippedException) { /* back to the menu */ }
            catch (QuitRequestedException) { op.Info("Back to the menu. Coil supply and 2401 are off."); bench.SafeOff(); }
        }
    }

    private static string PinMapLabel(RelayType t) =>
        $"{t.Id}: " + (t.PinsChecked is { Length: > 0 } when ? $"checked {when}"
            : t.Pins is not null ? "from the datasheet, not checked yet"
            : t.FramePins is not null ? "fitted poles not found yet"
            : "no pin map");

    /// <summary>
    /// Before the first test of a type in this session, offers to check its pin map if relays.json doesn't say it
    /// has been confirmed on a relay. Asks once per type per session.
    /// </summary>
    private static void OfferPinCheck(Bench bench, RelayCatalog catalog, RelayType type, HashSet<string> offered)
    {
        if (type.PinsChecked is { Length: > 0 } || !offered.Add(type.Id)) return;
        if (type.Pins is null && type.FramePins is null) return; // nothing to check against: prompts give pole numbers only
        var op = bench.Op;
        op.Warn(type.Pins is null
            ? $"relays.json doesn't know which pins the {type.Id}'s poles are on yet, so the prompts will give pole numbers only."
            : $"The {type.Id} pin map in relays.json is from the datasheet and hasn't been confirmed on a relay yet.");
        var check = op.Choose("Check the pin map first?", [true, false], b => b
            ? "Check it now, with a spare relay or one that has already been tested (the check energises the coil)"
            : "Carry on without checking");
        if (check) new PinCheck(bench, catalog).Run(type);
    }

    private static RelayUnderTest? PickRelay(Operator op, RelayCatalog catalog, AppSettings s)
    {
        var units = new[] { s.PatientUnit, s.DonorUnit, "(other…)" };
        var unit = op.Choose("Which unit is the relay from?", units, u => u);
        if (unit == "(other…)") unit = op.Ask("Unit label:");
        if (unit.Length == 0) return null;

        var positions = catalog.Types.SelectMany(t => t.Positions.Select(p => (Type: t, p.Ref, p.Critical)))
            .OrderBy(x => x.Ref, StringComparer.Ordinal).ToList();
        var choices = positions.Select(p => $"{p.Ref}  ({p.Type.Id}{(p.Critical ? ", critical" : "")})").Append("(type a designator…)").ToList();
        var pick = op.Choose($"Designator in the {unit} (as on its board):", choices, c => c);
        string designator;
        RelayType? type;
        if (pick == "(type a designator…)")
        {
            designator = RelayCatalog.NormaliseDesignator(op.Ask("Designator, e.g. A6K3:"));
            if (designator.Length == 0) return null;
            type = catalog.TypeAt(designator);
            if (type is null || !op.Confirm($"Type {type.Id}?", true))
                type = op.Choose("Relay type:", catalog.Types, t => t.ToString());
        }
        else
        {
            designator = pick.Split(' ', 2)[0];
            type = catalog.TypeAt(designator)!;
            if (!unit.Equals(s.PatientUnit, StringComparison.OrdinalIgnoreCase))
                op.Dim($"(Assuming the {unit}'s {designator} is the same {type.Id} as the 5440B's — check the part.)");
        }
        return new RelayUnderTest(unit, designator, type);
    }

    private static void RankAndWrite(AppSettings s, RelayCatalog catalog, string resultsRoot, Operator op)
    {
        op.Heading("Ranking across all sessions");
        var ranking = new Ranking(s, catalog);
        ranking.Build(resultsRoot);
        ranking.Show();
        var (csv, md) = ranking.Write(resultsRoot);
        op.Good($"Wrote {csv}");
        op.Good($"Wrote {md}");
    }

    // ------------------------------------------------------------------ settings

    private static readonly string[] EditableSettings =
    [
        nameof(AppSettings.GpibBoard), nameof(AppSettings.DmmAddress), nameof(AppSettings.SmuAddress),
        nameof(AppSettings.SupplyResource), nameof(AppSettings.CoilChannel), nameof(AppSettings.SmuTerminals),
        nameof(AppSettings.TestCurrentA), nameof(AppSettings.ComplianceV),
        nameof(AppSettings.CyclesPerContact), nameof(AppSettings.ExerciseCycles), nameof(AppSettings.ThermalSettleSeconds),
        nameof(AppSettings.MaxContactOhms), nameof(AppSettings.MaxSpreadOhms), nameof(AppSettings.MaxThermalEmfV),
        nameof(AppSettings.PatientUnit), nameof(AppSettings.DonorUnit), nameof(AppSettings.ShowTraffic),
    ];

    private static void ShowSettings(AppSettings s, string path)
    {
        var t = new Table().Border(TableBorder.Rounded).AddColumn("Setting").AddColumn("Value");
        foreach (var p in typeof(AppSettings).GetProperties().Where(p => p.CanWrite))
            t.AddRow(p.Name, Markup.Escape(Convert.ToString(p.GetValue(s), Num.Inv) ?? ""));
        t.Caption($"[grey]{Markup.Escape(path)} — edit at start-up, or in the file[/]");
        AnsiConsole.Write(t);
    }

    private static void EditSettings(AppSettings s, Operator op, string path)
    {
        while (true)
        {
            var t = new Table().Border(TableBorder.Rounded).AddColumn("Setting").AddColumn("Value");
            foreach (var name in EditableSettings)
                t.AddRow(name, Markup.Escape(Convert.ToString(typeof(AppSettings).GetProperty(name)!.GetValue(s), Num.Inv) ?? ""));
            t.Caption("[grey]Everything else (timing, NPLC) is in the settings file[/]");
            AnsiConsole.Write(t);
            if (op.Confirm("Use these settings?", true)) break;
            var name2 = op.Choose("Change which?", EditableSettings, x => x);
            var prop = typeof(AppSettings).GetProperty(name2)!;
            var current = Convert.ToString(prop.GetValue(s), Num.Inv) ?? "";
            var text = op.Ask($"{name2}:", current);
            try
            {
                object value = prop.PropertyType == typeof(int) ? int.Parse(text, Num.Inv)
                    : prop.PropertyType == typeof(double) ? Num.Parse(text)
                    : prop.PropertyType == typeof(bool) ? bool.Parse(text)
                    : text;
                prop.SetValue(s, value);
            }
            catch (Exception ex) { op.Warn($"Not changed: {ex.Message}"); }
        }
        s.Save(path);
    }

    // ------------------------------------------------------------------ simulation script

    private static void AutoScript(Bench bench, ResultFiles files, RelayCatalog catalog, AppSettings s, string resultsRoot)
    {
        BenchTools.Zero(bench);
        new PinCheck(bench, catalog).Run(catalog.Find("AZ431-4C")!);
        new PinCheck(bench, catalog).Run(catalog.Find("R10-6C")!);
        var plan = new (string Unit, string Des, Plan Plan)[]
        {
            (s.PatientUnit, "A6K6", Plan.Full), (s.DonorUnit, "A6K6", Plan.Full),
            (s.PatientUnit, "A4K3", Plan.Quick), (s.DonorUnit, "A4K3", Plan.Quick),
            (s.PatientUnit, "A7K1", Plan.Full), (s.DonorUnit, "A7K1", Plan.Quick),
        };
        foreach (var (unit, des, p) in plan)
            new RelayTest(bench, files).Run(new RelayUnderTest(unit, des, catalog.TypeAt(des)!), p);
        RankAndWrite(s, catalog, resultsRoot, bench.Op);
    }
}
