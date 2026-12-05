using RelaySorter5440.Infrastructure;
using RelaySorter5440.Model;

namespace RelaySorter5440.Instruments.Simulation;

/// <summary>
/// Told where the leads are and which relay is in the jig. The real bench ignores it; the simulated bench
/// uses it to decide what the instruments read.
/// </summary>
public interface IBenchObserver
{
    void RelayInserted(string label, RelayType type);
    void LeadsOn(int pole, Side side);
    /// <summary>The 2401 leads on two socket pins (pin check).</summary>
    void LeadsOnPins(string pinA, string pinB);
    void LeadsOnZeroBar();
    void LeadsOff();
}

public sealed class NullBenchObserver : IBenchObserver
{
    public void RelayInserted(string label, RelayType type) { }
    public void LeadsOn(int pole, Side side) { }
    public void LeadsOnPins(string pinA, string pinB) { }
    public void LeadsOnZeroBar() { }
    public void LeadsOff() { }
}

/// <summary>Simulated relay: each contact has a base resistance, an optional as-found film that wears off
/// with operations, occasional high closures, and a thermal EMF that grows as the coil warms.</summary>
internal sealed class SimRelay
{
    private readonly Random _rng;
    public RelayType Type { get; }
    public double PullInV { get; }
    public double DropOutV { get; }
    public double CoilOhms { get; }
    public int Operations { get; set; }
    public bool Closed { get; set; }
    public DateTime CoilOnSince { get; set; } = DateTime.MaxValue;

    private readonly double[,] _base;      // [pole, side]
    private readonly double[,] _film;      // as-found extra, wears off
    private readonly double[,] _flakiness; // probability of a high closure
    private readonly double[,] _emf;       // hot thermal EMF (V)
    private readonly double[,] _now;       // resistance of the current closure

    public SimRelay(RelayType type, int seed)
    {
        Type = type;
        _rng = new Random(seed);
        var n = type.Poles;
        _base = new double[n, 2]; _film = new double[n, 2]; _flakiness = new double[n, 2];
        _emf = new double[n, 2]; _now = new double[n, 2];
        var badRelay = _rng.NextDouble() < 0.3;
        for (var p = 0; p < n; p++)
            for (var s = 0; s < 2; s++)
            {
                _base[p, s] = 0.015 + _rng.NextDouble() * 0.035;
                _film[p, s] = _rng.NextDouble() < (badRelay ? 0.6 : 0.15) ? 0.2 + _rng.NextDouble() * 3 : 0;
                _flakiness[p, s] = badRelay && _rng.NextDouble() < 0.4 ? 0.15 : 0.001;
                _emf[p, s] = (0.2 + _rng.NextDouble() * (badRelay ? 6 : 2.5)) * 1e-6 * (_rng.NextDouble() < 0.5 ? -1 : 1);
                _now[p, s] = _base[p, s] + _film[p, s];
            }
        PullInV = 2.4 + _rng.NextDouble() * (badRelay ? 1.4 : 0.6);
        DropOutV = 0.7 + _rng.NextDouble() * 0.6;
        CoilOhms = 45 + _rng.NextDouble() * 10;
    }

    /// <summary>Called on every transition: draws a new closure resistance for each contact.</summary>
    public void Operate()
    {
        Operations++;
        for (var p = 0; p < Type.Poles; p++)
            for (var s = 0; s < 2; s++)
            {
                _film[p, s] *= 0.97; // film wears with operations
                var spike = _rng.NextDouble() < _flakiness[p, s] ? 0.05 + _rng.NextDouble() * 0.5 : 0;
                _now[p, s] = _base[p, s] + _film[p, s] + spike + _rng.NextDouble() * 0.0008;
            }
    }

    public double Resistance(int pole, Side side) => _now[pole - 1, (int)side];

    public double Emf(int pole, Side side, double heat) =>
        // A little EMF even cold (lead-to-pin junctions); most of it comes with coil heating.
        _emf[pole - 1, (int)side] * (0.15 + 0.85 * heat);

    public bool IsMade(Side side) => side == Side.NO ? Closed : !Closed;
}

/// <summary>The simulated bench: one relay in the jig, a coil supply, the 2401 and the 3458A on the leads.</summary>
public sealed class SimBench : IBenchObserver
{
    private readonly Random _rng = new(5440);
    private readonly Dictionary<string, SimRelay> _relays = new(StringComparer.OrdinalIgnoreCase);
    private SimRelay? _relay;
    private int _pole;
    private Side _side;
    private bool _zeroBar;
    private bool _leadsOn;
    private bool _noPath;                 // leads on two pins that no contact joins
    private List<PolePins> _layout = [];  // where the inserted relay's poles really are

    public const double LeadOffsetV = 0.18e-6;
    public const double LeadOhms = 0.06;

    // supply
    internal double CoilVolts { get; private set; }
    internal bool CoilOn { get; private set; }
    // smu
    internal double SmuAmps { get; set; }
    internal bool SmuOn { get; set; }
    internal double ComplianceV { get; set; } = 0.02;

    public void RelayInserted(string label, RelayType type)
    {
        var key = $"{label}|{type.Id}"; // the same label (e.g. "spare") can be used for relays of different types
        if (!_relays.TryGetValue(key, out var r))
        {
            r = new SimRelay(type, label.GetHashCode(StringComparison.OrdinalIgnoreCase) ^ 5440);
            _relays[key] = r;
        }
        _relay = r;
        _layout = Layout(type);
        _leadsOn = false;
        UpdateCoil();
    }

    /// <summary>
    /// The simulated relay's real pin layout: its pins if listed; otherwise its frame positions with every third one
    /// left empty (a 6-pole frame with 4 poles fitted has P3 and P6 empty).
    /// </summary>
    private static List<PolePins> Layout(RelayType t)
    {
        if (t.Pins is { } pins) return pins;
        if (t.FramePins is { } frame)
        {
            var fitted = frame.Where((_, i) => i % 3 != 2).ToList();
            return fitted.Count == t.Poles ? fitted : frame.Take(t.Poles).ToList();
        }
        return [];
    }

    public void LeadsOn(int pole, Side side) { _pole = pole; _side = side; _zeroBar = false; _noPath = false; _leadsOn = true; }

    public void LeadsOnPins(string pinA, string pinB)
    {
        _zeroBar = false;
        _leadsOn = true;
        _noPath = true;
        for (var i = 0; i < _layout.Count; i++)
        {
            var p = _layout[i];
            var other = p.Com == pinA ? pinB : p.Com == pinB ? pinA : null;
            if (other is null) continue;
            if (other == p.Nc) { _pole = i + 1; _side = Side.NC; _noPath = false; }
            else if (other == p.No) { _pole = i + 1; _side = Side.NO; _noPath = false; }
        }
    }

    public void LeadsOnZeroBar() { _zeroBar = true; _noPath = false; _leadsOn = true; }
    public void LeadsOff() { _leadsOn = false; _zeroBar = false; _noPath = false; }

    internal void SetCoil(double volts, bool on)
    {
        CoilVolts = volts;
        CoilOn = on;
        UpdateCoil();
    }

    private void UpdateCoil()
    {
        if (_relay is null) return;
        var v = CoilOn ? CoilVolts : 0;
        var was = _relay.Closed;
        if (!was && v >= _relay.PullInV) { _relay.Closed = true; _relay.CoilOnSince = DateTime.UtcNow; }
        else if (was && v <= _relay.DropOutV) _relay.Closed = false;
        if (was != _relay.Closed) _relay.Operate();
        if (!CoilOn) _relay.CoilOnSince = DateTime.MaxValue;
        else if (_relay.CoilOnSince == DateTime.MaxValue) _relay.CoilOnSince = DateTime.UtcNow;
    }

    internal double CoilAmps => _relay is null || !CoilOn ? 0 : CoilVolts / _relay.CoilOhms;

    /// <summary>Coil heating 0..1. Sim time runs fast: the thermal settle wait is shortened by the operator time scale.</summary>
    private double Heat()
    {
        if (_relay is null || !CoilOn || _relay.CoilOnSince == DateTime.MaxValue) return 0;
        var s = (DateTime.UtcNow - _relay.CoilOnSince).TotalSeconds * SimTimeScale;
        return 1 - Math.Exp(-s / 60.0);
    }

    public double SimTimeScale { get; set; } = 1;

    private double Noise(double sd) => sd * (_rng.NextDouble() + _rng.NextDouble() + _rng.NextDouble() - 1.5) * 2;

    /// <summary>Resistance in the current loop, or null if the loop is open.</summary>
    private double? LoopOhms()
    {
        if (!_leadsOn) return null;
        if (_zeroBar) return 0.00015;           // the ZERO pour, JIG-BOM §2.6
        if (_relay is null || _noPath) return null;
        return _relay.IsMade(_side) ? _relay.Resistance(_pole, _side) : null;
    }

    private double LoopEmf()
    {
        if (!_leadsOn) return 0;
        if (_zeroBar || _relay is null) return LeadOffsetV;
        return LeadOffsetV + _relay.Emf(_pole, _side, Heat());
    }

    /// <summary>What the 3458A sees across the contact (4-wire).</summary>
    internal double DmmVolts(double nplc)
    {
        var noise = Noise(40e-9 / Math.Sqrt(Math.Max(nplc, 1) / 10));
        var r = LoopOhms();
        if (!_leadsOn) return Noise(5e-6);
        var i = SmuOn ? SmuAmps : 0;
        if (r is null) return i == 0 ? Noise(1e-6) : Math.Sign(i) * ComplianceV * 0.999;
        return i * r.Value + LoopEmf() + noise;
    }

    /// <summary>What the 2401 measures at its own terminals (2-wire, through the leads).</summary>
    internal (double V, double I) SmuReading()
    {
        if (!SmuOn) return (0, 0);
        var r = LoopOhms();
        if (r is null) return (Math.Sign(SmuAmps) * ComplianceV, SmuAmps * 1e-4);
        var v = SmuAmps * (r.Value + LeadOhms) + LoopEmf();
        if (Math.Abs(v) > ComplianceV) return (Math.Sign(v) * ComplianceV, ComplianceV / (r.Value + LeadOhms));
        return (v + Noise(1e-6), SmuAmps * (1 + Noise(2e-5)));
    }
}

/// <summary>Base for the simulated message-based instruments: queues replies to queries.</summary>
public abstract class SimSession(string name, string resource) : IVisaSession
{
    private readonly Queue<string> _replies = new();
    public string Name { get; } = name;
    public string Resource { get; } = resource;
    public int TimeoutMs { get; set; } = 10_000;

    public void Write(string command)
    {
        var reply = Handle(command.Trim());
        if (reply is not null) _replies.Enqueue(reply);
    }

    public string ReadString() =>
        _replies.Count > 0 ? _replies.Dequeue() : throw new TimeoutException($"{Name}: read with nothing to read (simulation)");

    public int ReadStatusByte() => 0;
    public void Clear() => _replies.Clear();
    public void Dispose() { }

    /// <summary>Returns the reply for a query, or null for a command.</summary>
    protected abstract string? Handle(string command);

    protected static string Arg(string command) => command.Contains(' ') ? command[(command.IndexOf(' ') + 1)..].Trim() : "";
}

public sealed class Sim3458a(SimBench bench, string resource) : SimSession("3458A", resource)
{
    private double _nplc = 10;

    protected override string? Handle(string c)
    {
        var u = c.ToUpperInvariant();
        if (u.StartsWith("NPLC")) { _nplc = Num.Parse(Arg(c)); return null; }
        return u switch
        {
            "ID?" => "HP3458A",
            "ERRSTR?" => "0,\"NO ERROR\"",
            "AUXERR?" => "0",
            "TRIG SGL" => Sleep(Num.R(bench.DmmVolts(_nplc))),
            _ => null,
        };
    }

    private string Sleep(string reply)
    {
        Thread.Sleep((int)Math.Clamp(_nplc / 10, 1, 20));
        return reply;
    }
}

public sealed class Sim2401(SimBench bench, string resource) : SimSession("2401", resource)
{
    private double _comp = 0.02;

    protected override string? Handle(string c)
    {
        var u = c.ToUpperInvariant();
        if (u.StartsWith(":SENS:VOLT:PROT ")) { _comp = Num.Parse(Arg(c)); bench.ComplianceV = _comp; return null; }
        if (u.StartsWith(":SOUR:CURR ")) { bench.SmuAmps = Num.Parse(Arg(c)); return null; }
        if (u == ":OUTP ON") { bench.SmuOn = true; return null; }
        if (u == ":OUTP OFF") { bench.SmuOn = false; return null; }
        return u switch
        {
            "*IDN?" => "KEITHLEY INSTRUMENTS INC.,MODEL 2401,SIM0001,C30   Mar 17 2006 09:29:29/A02  /K/J",
            ":SENS:VOLT:PROT?" => Num.R(_comp),
            ":SYST:ERR?" => "0,\"No error\"",
            ":READ?" => Format(bench.SmuReading()),
            _ => null,
        };
    }

    private static string Format((double V, double I) r) => r.V.ToString("E6", Num.Inv) + "," + r.I.ToString("E6", Num.Inv);
}

public sealed class SimDp832(SimBench bench, string resource, int channel) : SimSession("DP832", resource)
{
    private double _volts;
    private bool _on;

    protected override string? Handle(string c)
    {
        var u = c.ToUpperInvariant();
        if (u.StartsWith($":SOUR{channel}:VOLT ")) { _volts = Num.Parse(Arg(c)); Apply(); return null; }
        if (u == $":OUTP CH{channel},ON") { _on = true; Apply(); return null; }
        if (u == $":OUTP CH{channel},OFF") { _on = false; Apply(); return null; }
        if (u.StartsWith(":MEAS:VOLT?")) return Num.R(_on ? _volts : 0);
        if (u.StartsWith(":MEAS:CURR?")) return Num.R(Math.Round(bench.CoilAmps, 4));
        return u == "*IDN?" ? "RIGOL TECHNOLOGIES,DP832,SIM0000001,00.01.16" : null;
    }

    private void Apply() => bench.SetCoil(_volts, _on);
}
