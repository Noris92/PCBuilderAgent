using System.Text.Json;
using System.Text.RegularExpressions;

namespace PcBuilder.Agent.Knowledge;

/// <summary>
/// Approximate relative performance of CPUs and GPUs (Data/performance-index.json).
/// Lets the agent compare parts that are NOT in the catalog (e.g. a game's "GTX 1060" requirement)
/// with parts that are (e.g. "RTX 5050"), and lets the planner enforce "at least as fast as X".
/// GPU index: RTX 3060 = 100. CPU index: Ryzen 5 5600 = 100.
/// </summary>
public sealed partial class PerformanceIndex
{
    private readonly List<(string Kind, string Pattern, string[] Tokens, int Score)> _entries = [];

    public PerformanceIndex(string jsonPath)
    {
        if (!File.Exists(jsonPath)) return;
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        foreach (var kind in new[] { "gpu", "cpu" })
            if (doc.RootElement.TryGetProperty(kind, out var table))
                foreach (var p in table.EnumerateObject())
                    _entries.Add((kind, p.Name, Tokenize(p.Name), p.Value.GetInt32()));
        // Longest pattern first: "rtx 3060 ti" must win over "rtx 3060".
        _entries.Sort((a, b) => b.Pattern.Length.CompareTo(a.Pattern.Length));
    }

    public sealed record Match(string Kind, string Model, int Score);

    /// <summary>Best (longest) match for one part name, e.g. "MSI GeForce RTX 5060 SHADOW 2X OC 8GB".</summary>
    public Match? Find(string name, string? kind = null)
    {
        var tokens = Tokenize(name);
        foreach (var e in _entries)
            if ((kind is null || e.Kind == kind) && Matches(tokens, e.Tokens))
                return new Match(e.Kind, e.Pattern, e.Score);
        return null;
    }

    /// <summary>
    /// All models named in a free text such as a Steam requirement line
    /// ("GeForce GTX 1060 6GB or Radeon RX 580 8GB or Arc A380"). Shorter patterns hidden inside a
    /// longer match ("rtx 3060" inside "rtx 3060 ti") are dropped.
    /// </summary>
    public List<Match> FindAll(string text, string? kind = null)
    {
        var tokens = Tokenize(text);
        var found = new List<Match>();
        foreach (var e in _entries)
        {
            if (kind is not null && e.Kind != kind) continue;
            if (!Matches(tokens, e.Tokens)) continue;
            if (found.Any(f => f.Kind == e.Kind && f.Model.StartsWith(e.Pattern, StringComparison.Ordinal))) continue;
            found.Add(new Match(e.Kind, e.Pattern, e.Score));
        }
        return found;
    }

    /// <summary>Highest score among the models in a requirement text ("X or Y" = need X-level power).</summary>
    public int? RequiredScore(string? text, string kind) =>
        string.IsNullOrWhiteSpace(text) ? null : FindAll(text, kind).Select(m => (int?)m.Score).Max();

    // Pattern tokens must appear contiguously; the last one may be a prefix ("12400" ~ "12400f").
    // Memory-size tokens like "6gb" may appear anywhere ("RTX 3050 Pegasus 6GB").
    private static bool Matches(string[] text, string[] pattern)
    {
        var core = pattern.Where(t => !MemToken().IsMatch(t)).ToArray();
        var mem = pattern.Where(t => MemToken().IsMatch(t)).ToArray();
        if (mem.Any(m => !text.Contains(m))) return false;
        for (var i = 0; i + core.Length <= text.Length; i++)
        {
            var ok = true;
            for (var k = 0; k < core.Length && ok; k++)
                ok = k == core.Length - 1 ? text[i + k].StartsWith(core[k], StringComparison.Ordinal) && !LongerModel(text[i + k], core[k])
                                          : text[i + k] == core[k];
            if (ok) return true;
        }
        return false;
    }

    // "12400" may match "12400f" / "12400k" but "rx 580" must not match "rx 5800".
    private static bool LongerModel(string token, string prefix) =>
        token.Length > prefix.Length && char.IsDigit(prefix[^1]) && char.IsDigit(token[prefix.Length]);

    private static string[] Tokenize(string s) =>
        NonAlnum().Split(s.ToLowerInvariant()).Where(t => t.Length > 0).ToArray();

    [GeneratedRegex("[^a-z0-9]+")] private static partial Regex NonAlnum();
    [GeneratedRegex(@"^\d+gb$")] private static partial Regex MemToken();
}
