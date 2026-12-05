using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RelaySorter5440.Model;

/// <summary>
/// Writes pin-check results back into relays.json. Edits the JSON tree rather than re-serialising the catalogue, so
/// the "_comment" lines and any other fields survive, and writes it in the file's hand-edited layout (short objects
/// and arrays on one line).
/// </summary>
public static class RelayCatalogFile
{
    private static readonly JsonSerializerOptions ValueJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonDocumentOptions ReadOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private const int LineWidth = 120;

    /// <summary>Sets the type's pinsChecked note and, if <paramref name="pins"/> is given, its pins. Keeps a .bak copy.</summary>
    public static void SavePins(string path, string typeId, List<PolePins>? pins, string pinsChecked)
    {
        var root = JsonNode.Parse(File.ReadAllText(path), documentOptions: ReadOptions)?.AsObject()
                   ?? throw new InvalidDataException($"{path} is empty");
        var types = Get(root, "types")?.AsArray() ?? throw new InvalidDataException($"{path} has no \"types\"");
        var type = types.OfType<JsonObject>().FirstOrDefault(t => string.Equals(Get(t, "id")?.GetValue<string>(), typeId, StringComparison.OrdinalIgnoreCase))
                   ?? throw new InvalidDataException($"{path} has no type {typeId}");

        if (pins is not null)
        {
            var array = new JsonArray(pins.Select(p => (JsonNode)new JsonObject { ["com"] = p.Com, ["nc"] = p.Nc, ["no"] = p.No }).ToArray());
            Set(type, "pins", array, after: "coilVolts");
        }
        Set(type, "pinsChecked", JsonValue.Create(pinsChecked), after: "pins");

        File.Copy(path, path + ".bak", overwrite: true);
        File.WriteAllText(path, Format(root) + "\n", new UTF8Encoding(false));
    }

    /// <summary>
    /// The relays.json in the project source folder, when the app is running from that project's bin folder (dotnet run
    /// or a debug build); null otherwise, or when <paramref name="loadedPath"/> is already the source copy.
    /// </summary>
    public static string? FindSourceCopy(string loadedPath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "relays.json");
            if (File.Exists(Path.Combine(dir.FullName, "RelaySorter5440.csproj")) && File.Exists(candidate))
                return Path.GetFullPath(candidate).Equals(Path.GetFullPath(loadedPath), StringComparison.OrdinalIgnoreCase) ? null : candidate;
        }
        return null;
    }

    // ------------------------------------------------------------------ JSON tree

    private static JsonNode? Get(JsonObject o, string name) =>
        o.FirstOrDefault(kv => kv.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>Replaces a property in place (whatever its case), or inserts it after another one (or at the end).</summary>
    private static void Set(JsonObject o, string name, JsonNode? value, string after)
    {
        var existing = o.Select(kv => kv.Key).FirstOrDefault(k => k.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            o[existing] = value;
            return;
        }
        var anchor = o.Select(kv => kv.Key).FirstOrDefault(k => k.Equals(after, StringComparison.OrdinalIgnoreCase));
        if (anchor is null) o[name] = value;
        else o.Insert(o.IndexOf(anchor) + 1, name, value);
    }

    // ------------------------------------------------------------------ layout

    public static string Format(JsonNode? node)
    {
        var sb = new StringBuilder();
        Write(sb, node, 0);
        return sb.ToString();
    }

    private static void Write(StringBuilder sb, JsonNode? node, int indent)
    {
        if (Inline(node) is { } one && (node is null or JsonValue || indent + one.Length <= LineWidth))
        {
            sb.Append(one);
            return;
        }
        switch (node)
        {
            case JsonObject o:
                sb.Append("{\n");
                var i = 0;
                foreach (var (key, value) in o)
                {
                    sb.Append(' ', indent + 2).Append(JsonSerializer.Serialize(key, ValueJson)).Append(": ");
                    Write(sb, value, indent + 2);
                    sb.Append(++i < o.Count ? ",\n" : "\n");
                }
                sb.Append(' ', indent).Append('}');
                break;
            case JsonArray a:
                sb.Append("[\n");
                for (var j = 0; j < a.Count; j++)
                {
                    sb.Append(' ', indent + 2);
                    Write(sb, a[j], indent + 2);
                    sb.Append(j + 1 < a.Count ? ",\n" : "\n");
                }
                sb.Append(' ', indent).Append(']');
                break;
        }
    }

    /// <summary>One-line form for a scalar, or for an object/array that holds only scalars; null otherwise.</summary>
    private static string? Inline(JsonNode? node) => node switch
    {
        null => "null",
        JsonValue v => v.ToJsonString(ValueJson),
        JsonObject { Count: 0 } => "{}",
        JsonArray { Count: 0 } => "[]",
        JsonObject o when o.All(kv => kv.Value is null or JsonValue) =>
            "{ " + string.Join(", ", o.Select(kv => $"{JsonSerializer.Serialize(kv.Key, ValueJson)}: {Inline(kv.Value)}")) + " }",
        JsonArray a when a.All(x => x is null or JsonValue) =>
            "[" + string.Join(", ", a.Select(Inline)) + "]",
        _ => null,
    };
}
