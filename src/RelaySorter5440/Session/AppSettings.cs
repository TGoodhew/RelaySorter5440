using System.Text.Json;
using System.Text.Json.Serialization;

namespace RelaySorter5440.Session;

/// <summary>Configuration screen values, persisted to settings.json and offered again next time.</summary>
public sealed class AppSettings
{
    // ------------------------------------------------------------------ instruments
    public int GpibBoard { get; set; }
    public int DmmAddress { get; set; } = 22;
    public int SmuAddress { get; set; } = 24;
    public string SupplyResource { get; set; } = "TCPIP0::192.168.1.137::INSTR";
    /// <summary>DP832 channel that drives the relay coil (1–3).</summary>
    public int CoilChannel { get; set; } = 1;
    public double CoilCurrentLimitA { get; set; } = 0.25;
    /// <summary>DP832 over-voltage protection on the coil channel.</summary>
    public double CoilOvpV { get; set; } = 6.0;
    /// <summary>2401 terminals the leads are on: FRONT or REAR.</summary>
    public string SmuTerminals { get; set; } = "FRONT";

    // ------------------------------------------------------------------ dry-circuit measurement
    /// <summary>Test current through the contact (A). 1 mA with 20 mV compliance is dry circuit (ASTM B667 style).</summary>
    public double TestCurrentA { get; set; } = 1e-3;
    /// <summary>2401 voltage compliance (V): the open-circuit voltage the contact can ever see.</summary>
    public double ComplianceV { get; set; } = 0.020;
    /// <summary>3458A NPLC for as-found and cycle readings.</summary>
    public double Nplc { get; set; } = 10;
    /// <summary>3458A NPLC for thermal EMF and the lead zero.</summary>
    public double ThermalNplc { get; set; } = 100;
    /// <summary>3458A readings averaged at each polarity, as-found and hot.</summary>
    public int ReadingsPerPolarity { get; set; } = 3;
    /// <summary>Readings per polarity during cycling (speed).</summary>
    public int CycleReadingsPerPolarity { get; set; } = 1;
    /// <summary>Wait after changing the 2401 current before reading (ms).</summary>
    public int SourceSettleMs { get; set; } = 300;
    /// <summary>Wait after switching the coil before measuring (ms): bounce plus settling.</summary>
    public int CoilSettleMs { get; set; } = 400;

    // ------------------------------------------------------------------ test plan
    /// <summary>Closures measured per contact in the repeatability phase.</summary>
    public int CyclesPerContact { get; set; } = 20;
    /// <summary>Un-measured on/off cycles in the exercise phase.</summary>
    public int ExerciseCycles { get; set; } = 200;
    public int ExerciseOnMs { get; set; } = 100;
    public int ExerciseOffMs { get; set; } = 100;
    /// <summary>Coil-on time before the hot thermal-EMF readings (s).</summary>
    public int ThermalSettleSeconds { get; set; } = 180;
    public double PullInStepV { get; set; } = 0.05;
    public int PullInDwellMs { get; set; } = 150;

    // ------------------------------------------------------------------ judging (starting points: tune from the population)
    public double MaxContactOhms { get; set; } = 0.100;
    public double MaxSpreadOhms { get; set; } = 0.020;
    public double MaxThermalEmfV { get; set; } = 5e-6;
    /// <summary>Pull-in above this fraction of rated coil voltage is a fail.</summary>
    public double MaxPullInFraction { get; set; } = 0.75;

    // ------------------------------------------------------------------ labels
    public string PatientUnit { get; set; } = "5440B";
    public string DonorUnit { get; set; } = "Donor";
    public string ResultsRoot { get; set; } = "";
    public bool ShowTraffic { get; set; }

    public string DmmResource => $"GPIB{GpibBoard}::{DmmAddress}::INSTR";
    public string SmuResource => $"GPIB{GpibBoard}::{SmuAddress}::INSTR";

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RelaySorter5440", "settings.json");

    public static AppSettings Load(string path)
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Json) ?? new AppSettings();
        }
        catch (JsonException) { /* corrupt settings: start from defaults */ }
        return new AppSettings();
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
    }

    /// <summary>
    /// Results folder: the setting if given, else "results" in the repo root (the folder holding
    /// RelaySorter5440.slnx above the exe), else "results" in the current directory.
    /// </summary>
    public string ResolveResultsRoot()
    {
        if (!string.IsNullOrWhiteSpace(ResultsRoot)) return ResultsRoot;
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "RelaySorter5440.slnx")))
                return Path.Combine(dir.FullName, "results");
            dir = dir.Parent;
        }
        return Path.Combine(Environment.CurrentDirectory, "results");
    }
}
