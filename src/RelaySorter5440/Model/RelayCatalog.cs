using System.Text.Json;
using System.Text.Json.Serialization;

namespace RelaySorter5440.Model;

public enum Side { NC, NO }

/// <summary>Socket pins of one pole (optional; from the relay datasheet or mapped with Probe mode).</summary>
public sealed class PolePins
{
    public string Com { get; set; } = "";
    public string Nc { get; set; } = "";
    public string No { get; set; } = "";
}

public sealed class Position
{
    public string Ref { get; set; } = "";
    /// <summary>Low-level sense/divider/reference path in an oven: gets the lowest-EMF relays.</summary>
    public bool Critical { get; set; }
}

public sealed class RelayType
{
    public string Id { get; set; } = "";
    public string Description { get; set; } = "";
    public int Poles { get; set; }
    /// <summary>"C" (changeover: NC and NO per pole) or "A" (make only: NO).</summary>
    public string Form { get; set; } = "C";
    public double CoilVolts { get; set; } = 4.5;
    /// <summary>The two coil pins, e.g. ["1", "4"] (optional).</summary>
    public List<string>? CoilPins { get; set; }
    public List<PolePins>? Pins { get; set; }
    /// <summary>
    /// Every pole position the relay's frame can hold, when the type has fewer poles fitted than its frame (the
    /// AZ431: a 6-pole frame with 4 poles). Used by Check pin map to find the fitted ones when <see cref="Pins"/> is null.
    /// </summary>
    public List<PolePins>? FramePins { get; set; }
    /// <summary>When and on which relay Check pin map confirmed <see cref="Pins"/>; null until it has.</summary>
    public string? PinsChecked { get; set; }
    public List<Position> Positions { get; set; } = [];

    public bool HasNc => !Form.Equals("A", StringComparison.OrdinalIgnoreCase);

    public IEnumerable<Side> Sides => HasNc ? [Side.NC, Side.NO] : [Side.NO];

    public int ContactPaths => Poles * (HasNc ? 2 : 1);

    /// <summary>"pins 5–3" for a pole and side, or "" when the pin map is not filled in.</summary>
    public string PinText(int pole, Side side)
    {
        if (Pins is null || pole < 1 || pole > Pins.Count) return "";
        var p = Pins[pole - 1];
        var far = side == Side.NC ? p.Nc : p.No;
        if (string.IsNullOrWhiteSpace(p.Com) || string.IsNullOrWhiteSpace(far)) return "";
        return $" (COM pin {p.Com}, {side} pin {far})";
    }

    public string ComPinText(int pole)
    {
        if (Pins is null || pole < 1 || pole > Pins.Count || string.IsNullOrWhiteSpace(Pins[pole - 1].Com)) return "";
        return $" (pin {Pins[pole - 1].Com})";
    }

    public string FarPinText(int pole, Side side)
    {
        if (Pins is null || pole < 1 || pole > Pins.Count) return "";
        var far = side == Side.NC ? Pins[pole - 1].Nc : Pins[pole - 1].No;
        return string.IsNullOrWhiteSpace(far) ? "" : $" (pin {far})";
    }

    public override string ToString() => $"{Id} — {Description}";
}

public sealed class RelayCatalog
{
    public List<RelayType> Types { get; set; } = [];

    /// <summary>The file this catalogue was loaded from.</summary>
    [JsonIgnore]
    public string FilePath { get; private set; } = "";

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "relays.json");

    public static RelayCatalog Load(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"Relay catalogue not found: {path}");
        var cat = JsonSerializer.Deserialize<RelayCatalog>(File.ReadAllText(path), Json)
                  ?? throw new InvalidDataException($"{path} is empty");
        foreach (var t in cat.Types)
        {
            if (t.Poles < 1) throw new InvalidDataException($"{path}: type {t.Id} has no poles");
            if (t.Pins is { } pins && pins.Count != t.Poles)
                throw new InvalidDataException($"{path}: type {t.Id} has {pins.Count} pin entries for {t.Poles} poles");
            if (t.FramePins is { } frame && frame.Count < t.Poles)
                throw new InvalidDataException($"{path}: type {t.Id} has {frame.Count} frame positions for {t.Poles} poles");
            if (t.CoilPins is { } coil && coil.Count != 2)
                throw new InvalidDataException($"{path}: type {t.Id} coilPins should list 2 pins, not {coil.Count}");
        }
        cat.FilePath = Path.GetFullPath(path);
        return cat;
    }

    public RelayType? Find(string id) =>
        Types.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The type used at a 5440B position (e.g. A6K3), or null if the position isn't listed.</summary>
    public RelayType? TypeAt(string designator) =>
        Types.FirstOrDefault(t => t.Positions.Any(p => p.Ref.Equals(designator, StringComparison.OrdinalIgnoreCase)));

    public static string NormaliseDesignator(string d) => d.Trim().ToUpperInvariant().Replace(" ", "");
}
