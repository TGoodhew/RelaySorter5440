using RelaySorter5440.Infrastructure;

namespace RelaySorter5440.Instruments;

/// <summary>Rigol DP832 over LAN, one channel used as the relay coil supply.</summary>
public sealed class RigolDp832(IVisaSession io, int channel)
{
    public IVisaSession Io => io;
    public int Channel => channel;
    private string Ch => $"CH{channel}";

    public bool IsOn { get; private set; }
    public double SetVolts { get; private set; }

    public string Id() => io.Query("*IDN?").Trim();

    public void Initialise(double volts, double currentLimit, double ovp)
    {
        io.TimeoutMs = 5_000;
        io.Write($":OUTP {Ch},OFF");
        IsOn = false;
        io.Write($":OUTP:OVP:VAL {Ch},{Num.Cmd(ovp)}");
        io.Write($":OUTP:OVP {Ch},ON");
        io.Write($":SOUR{channel}:CURR {Num.Cmd(currentLimit)}");
        SetVoltage(volts);
    }

    public void SetVoltage(double volts)
    {
        io.Write($":SOUR{channel}:VOLT {Num.Cmd(Math.Round(volts, 3))}");
        SetVolts = volts;
    }

    public void Output(bool on)
    {
        io.Write($":OUTP {Ch},{(on ? "ON" : "OFF")}");
        IsOn = on;
    }

    public double MeasureVolts() => Num.Parse(io.Query($":MEAS:VOLT? {Ch}"));
    public double MeasureAmps() => Num.Parse(io.Query($":MEAS:CURR? {Ch}"));
}
