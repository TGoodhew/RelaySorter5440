using RelaySorter5440.Infrastructure;

namespace RelaySorter5440.Instruments;

/// <summary>
/// Keithley 2401 SourceMeter as a dry-circuit current source: sources a fixed DC current with a very low
/// voltage compliance, so an open (or filmed) contact never sees more than a few tens of millivolts.
/// 2-wire at the 2401; the contact voltage is read separately, 4-wire, by the 3458A.
/// </summary>
public sealed class Keithley2401(IVisaSession io)
{
    public IVisaSession Io => io;

    public double ComplianceV { get; private set; }

    public string Id() => io.Query("*IDN?").Trim();

    public void Initialise(double complianceV, string terminals)
    {
        io.TimeoutMs = 10_000;
        io.Clear();
        io.Write("*RST");
        io.Write("*CLS");
        io.Write(":SYST:BEEP:STAT OFF");
        io.Write($":ROUT:TERM {(terminals.Equals("REAR", StringComparison.OrdinalIgnoreCase) ? "REAR" : "FRON")}");
        io.Write(":SYST:RSEN OFF");                 // 2-wire: the 3458A does the sensing
        io.Write(":OUTP:SMOD HIMP");                // output relay opens when off
        io.Write(":SOUR:FUNC CURR");
        io.Write(":SOUR:CURR:MODE FIX");
        io.Write(":SOUR:CURR:RANG:AUTO OFF");
        io.Write(":SOUR:CURR:RANG 1E-3");
        io.Write(":SOUR:CURR 0");
        io.Write(":SENS:FUNC:CONC ON");
        io.Write(":SENS:FUNC \"VOLT:DC\",\"CURR:DC\"");
        io.Write(":SENS:VOLT:RANG:AUTO OFF");
        io.Write(":SENS:VOLT:RANG 0.2");
        io.Write($":SENS:VOLT:PROT {Num.Cmd(complianceV)}");
        io.Write(":SENS:VOLT:NPLC 1");
        io.Write(":SENS:CURR:NPLC 1");
        io.Write(":FORM:ELEM VOLT,CURR");
        ComplianceV = Num.Parse(io.Query(":SENS:VOLT:PROT?"));
    }

    /// <summary>Selects the 2401 current source range to suit <paramref name="amps"/>.</summary>
    public void SetRangeFor(double amps) => io.Write($":SOUR:CURR:RANG {Num.Cmd(Math.Abs(amps))}");

    public void SetCurrent(double amps) => io.Write($":SOUR:CURR {Num.Cmd(amps)}");

    public void Output(bool on) => io.Write(on ? ":OUTP ON" : ":OUTP OFF");

    /// <summary>One measurement with the output on: voltage at the 2401 terminals and measured current.</summary>
    public (double Volts, double Amps) Read()
    {
        var r = io.Query(":READ?").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (r.Length < 2) throw new FormatException($"2401 :READ? reply '{string.Join(",", r)}'");
        return (Num.Parse(r[0]), Num.Parse(r[1]));
    }

    /// <summary>True if the 2401 is in voltage compliance (the contact is open or very high).</summary>
    public bool InCompliance(double volts) => Math.Abs(volts) >= 0.9 * ComplianceV;

    public List<string> ReadErrors()
    {
        var list = new List<string>();
        for (var i = 0; i < 20; i++)
        {
            var e = io.Query(":SYST:ERR?").Trim();
            if (e.StartsWith('0') || e.StartsWith("+0")) break;
            list.Add(e);
        }
        return list;
    }
}
