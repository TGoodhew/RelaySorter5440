using System.Globalization;
using System.Text.RegularExpressions;

namespace RelaySorter5440.Infrastructure;

/// <summary>
/// Number formatting and parsing. Everything sent to an instrument or written to a file uses the invariant
/// culture, so a locale with decimal commas can never change a calibration value.
/// </summary>
public static partial class Num
{
    public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Value for an instrument command: invariant, up to 10 significant digits, no thousands separator.</summary>
    public static string Cmd(double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) throw new ArgumentOutOfRangeException(nameof(v), "not a finite number");
        var s = v.ToString("G10", Inv);
        return s;
    }

    /// <summary>Invariant round-trip text for files (CSV/JSON).</summary>
    public static string R(double v) => v.ToString("R", Inv);

    /// <summary>Invariant text with fixed significant digits.</summary>
    public static string G(double v, int digits = 8) => v.ToString("G" + digits, Inv);

    /// <summary>Parses a plain invariant number (e.g. "9.9999876", "-1.0E-6", "+1.00000E+01"). Rejects commas.</summary>
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim();
        if (t.Contains(',')) return false;
        return double.TryParse(t, NumberStyles.Float, Inv, out value) && double.IsFinite(value);
    }

    public static double Parse(string text) =>
        TryParse(text, out var v) ? v : throw new FormatException($"'{text}' is not a number");

    private static readonly Dictionary<string, double> Prefixes = new(StringComparer.Ordinal)
    {
        ["p"] = 1e-12, ["n"] = 1e-9, ["u"] = 1e-6, ["µ"] = 1e-6, ["μ"] = 1e-6, ["m"] = 1e-3,
        [""] = 1, ["k"] = 1e3, ["K"] = 1e3, ["M"] = 1e6, ["G"] = 1e9,
    };

    [GeneratedRegex(@"^\s*(?<num>[+-]?(\d+(\.\d*)?|\.\d+)([eE][+-]?\d+)?)\s*(?<pre>[pnuµμmkKMG]?)(?<unit>V|A|Ω|OHM|Ohm|ohm|Hz|HZ|hz)?\s*$")]
    private static partial Regex QuantityRegex();

    /// <summary>
    /// Parses a typed quantity with an optional SI prefix and unit: "10.000012", "9.9999 V", "10.00012k",
    /// "100 mV", "10 kΩ", "99.9998 kHz". The unit, if given, must match <paramref name="expectedUnit"/>.
    /// Decimal commas are rejected.
    /// </summary>
    public static bool TryParseQuantity(string? text, string expectedUnit, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text) || text.Contains(',')) return false;
        var m = QuantityRegex().Match(text);
        if (!m.Success) return false;
        var unit = m.Groups["unit"].Value;
        if (unit.Length > 0 && !UnitMatches(unit, expectedUnit)) return false;
        var pre = m.Groups["pre"].Value;
        // A bare "m" after a resistance or voltage is milli; "M" is mega. Both are explicit, so no ambiguity.
        if (!double.TryParse(m.Groups["num"].Value, NumberStyles.Float, Inv, out var n)) return false;
        value = n * Prefixes[pre];
        return double.IsFinite(value);
    }

    private static bool UnitMatches(string unit, string expected) =>
        NormaliseUnit(unit) == NormaliseUnit(expected);

    private static string NormaliseUnit(string u) => u.ToUpperInvariant() switch
    {
        "Ω" or "OHM" => "OHM",
        "HZ" => "HZ",
        var x => x,
    };

    private static readonly (double Scale, string Prefix)[] EngPrefixes =
    [
        (1e9, "G"), (1e6, "M"), (1e3, "k"), (1, ""), (1e-3, "m"), (1e-6, "µ"), (1e-9, "n"), (1e-12, "p"),
    ];

    /// <summary>Engineering format for display, e.g. 1.06E-6 V → "1.06 µV". <paramref name="sig"/> significant digits.</summary>
    public static string Eng(double v, string unit, int sig = 6)
    {
        if (double.IsNaN(v)) return "—";
        if (v == 0) return $"0 {unit}";
        var a = Math.Abs(v);
        foreach (var (scale, prefix) in EngPrefixes)
        {
            if (a >= scale * 0.9999999999 || scale == 1e-12)
            {
                var scaled = v / scale;
                return $"{FormatSig(scaled, sig)} {prefix}{unit}";
            }
        }
        return $"{FormatSig(v, sig)} {unit}";
    }

    /// <summary>Formats with <paramref name="sig"/> significant digits, keeping trailing zeros (no exponent).</summary>
    public static string FormatSig(double v, int sig)
    {
        if (v == 0) return "0";
        var magnitude = (int)Math.Floor(Math.Log10(Math.Abs(v)));
        var decimals = Math.Clamp(sig - 1 - magnitude, 0, 15);
        return v.ToString("F" + decimals, Inv);
    }

    /// <summary>Difference in parts per million of <paramref name="reference"/>.</summary>
    public static double Ppm(double value, double reference) =>
        reference == 0 ? double.NaN : (value - reference) / Math.Abs(reference) * 1e6;
}

/// <summary>Mean, sample standard deviation and the raw readings.</summary>
public sealed record ReadingStats(double Mean, double StdDev, double Min, double Max, IReadOnlyList<double> Raw)
{
    public static ReadingStats Of(IReadOnlyList<double> values)
    {
        if (values.Count == 0) throw new ArgumentException("no readings", nameof(values));
        var mean = values.Average();
        var sd = values.Count > 1 ? Math.Sqrt(values.Sum(x => (x - mean) * (x - mean)) / (values.Count - 1)) : 0;
        return new ReadingStats(mean, sd, values.Min(), values.Max(), values.ToArray());
    }

    /// <summary>The 3458A sends ±1.0E+38 on overload.</summary>
    public bool Overload => Raw.Any(x => Math.Abs(x) >= 1e37);
}
