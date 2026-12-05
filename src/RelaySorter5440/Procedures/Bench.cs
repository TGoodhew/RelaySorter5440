using RelaySorter5440.Infrastructure;
using RelaySorter5440.Instruments;
using RelaySorter5440.Instruments.Simulation;
using RelaySorter5440.Session;
using RelaySorter5440.Ui;

namespace RelaySorter5440.Procedures;

/// <summary>One dry-circuit contact measurement by current reversal.</summary>
public sealed record ContactReading(
    double IPos, double INeg, double VPos, double VNeg, double Ohms, double EmfV, bool Open, double Nplc)
{
    public static ContactReading OpenContact(double nplc) =>
        new(double.NaN, double.NaN, double.NaN, double.NaN, double.PositiveInfinity, double.NaN, true, nplc);
}

/// <summary>
/// The three instruments and the measurement primitives. The 2401 forces a small current through the
/// contact (+I then −I, compliance 20 mV); the 3458A reads the voltage across the contact pins 4-wire.
///   R   = (V+ − V−) / (I+ − I−)       (thermal EMF cancels)
///   EMF = (V+ + V−) / 2 − lead offset  (resistive drop cancels)
/// </summary>
public sealed class Bench(AppSettings settings, Hp3458a dmm, Keithley2401 smu, RigolDp832 supply,
    IBenchObserver observer, Operator op) : IDisposable
{
    public AppSettings Settings => settings;
    public Hp3458a Dmm => dmm;
    public Keithley2401 Smu => smu;
    public RigolDp832 Supply => supply;
    public IBenchObserver Observer => observer;
    public Operator Op => op;

    /// <summary>True on the simulated bench: results from it must not change relays.json.</summary>
    public bool Simulated { get; init; }

    /// <summary>Thermal offset of the leads and meter, from the zero step (V). NaN until measured.</summary>
    public double LeadOffsetV { get; set; } = double.NaN;
    public DateTime? LeadOffsetTime { get; set; }

    private bool _coilEnergised;

    /// <summary>True while the coil is driven at a non-zero voltage.</summary>
    public bool CoilOn => _coilEnergised;

    /// <summary>
    /// Switches the coil by stepping the DP832 setpoint between 0 V and the rated voltage with the output left
    /// on, so the supply's own output switch isn't cycled thousands of times. Then waits for the contacts.
    /// </summary>
    public void Coil(bool on, int? settleMs = null)
    {
        CoilVoltage(on ? CoilVolts : 0);
        op.Wait(settleMs ?? settings.CoilSettleMs);
    }

    /// <summary>Sets the coil voltage directly (turning the DP832 output on at 0 V first if it is off).</summary>
    public void CoilVoltage(double volts)
    {
        if (!supply.IsOn)
        {
            supply.SetVoltage(0);
            supply.Output(true);
        }
        supply.SetVoltage(volts);
        _coilEnergised = volts > 0;
    }

    /// <summary>Rated coil voltage of the relay currently in the jig.</summary>
    public double CoilVolts { get; set; } = 4.5;

    public (double Volts, double Amps) ReadCoil() => (supply.MeasureVolts(), supply.MeasureAmps());

    /// <summary>Dry-circuit measurement of whatever contact the leads are on.</summary>
    public ContactReading MeasureContact(int readingsPerPolarity, double nplc)
    {
        var i = settings.TestCurrentA;
        dmm.SetNplc(nplc);
        try
        {
            smu.SetCurrent(i);
            op.Wait(settings.SourceSettleMs);
            var (v1, i1) = smu.Read();
            if (smu.InCompliance(v1)) return ContactReading.OpenContact(nplc);
            var vp = dmm.ReadAverage(readingsPerPolarity);

            smu.SetCurrent(-i);
            op.Wait(settings.SourceSettleMs);
            var (v2, i2) = smu.Read();
            if (smu.InCompliance(v2)) return ContactReading.OpenContact(nplc);
            var vn = dmm.ReadAverage(readingsPerPolarity);

            // Use the 2401's measured currents; fall back to the programmed value if a reading is implausible.
            if (!(Math.Abs(i1 - i) < 0.05 * i)) i1 = i;
            if (!(Math.Abs(i2 + i) < 0.05 * i)) i2 = -i;

            var ohms = (vp - vn) / (i1 - i2);
            var emf = (vp + vn) / 2 - (double.IsNaN(LeadOffsetV) ? 0 : LeadOffsetV);
            return new ContactReading(i1, i2, vp, vn, ohms, emf, false, nplc);
        }
        finally
        {
            smu.SetCurrent(0);
        }
    }

    /// <summary>Quick open/closed check from the 2401 alone (2-wire, includes the leads).</summary>
    public (bool Closed, double Ohms2Wire) QuickCheck()
    {
        smu.SetCurrent(settings.TestCurrentA);
        op.Wait(60);
        var (v, a) = smu.Read();
        smu.SetCurrent(0);
        var closed = !smu.InCompliance(v);
        return (closed, closed && a != 0 ? v / a : double.PositiveInfinity);
    }

    /// <summary>Lead/meter thermal offset with all four leads on the copper shorting bar, source at 0 A.</summary>
    public (double OffsetV, double ShortOhms) MeasureLeadZero()
    {
        dmm.SetNplc(settings.ThermalNplc);
        smu.SetCurrent(0);
        op.Wait(settings.SourceSettleMs);
        var offset = dmm.ReadAverage(Math.Max(3, settings.ReadingsPerPolarity));
        var saved = LeadOffsetV;
        LeadOffsetV = 0;
        var r = MeasureContact(settings.ReadingsPerPolarity, settings.Nplc);
        LeadOffsetV = saved;
        return (offset, r.Ohms);
    }

    /// <summary>Puts everything in a safe state: coil off, 2401 at 0 A and output off.</summary>
    public void SafeOff()
    {
        try { supply.Output(false); supply.SetVoltage(0); } catch { /* best effort */ }
        _coilEnergised = false;
        try { smu.SetCurrent(0); smu.Output(false); } catch { /* best effort */ }
    }

    public void Dispose()
    {
        SafeOff();
        dmm.Io.Dispose();
        smu.Io.Dispose();
        supply.Io.Dispose();
    }
}
