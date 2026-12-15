using System.ComponentModel;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using PcBuilder.Agent.Knowledge;

namespace PcBuilder.Agent.Tools;

/// <summary>
/// Tool 6 + 7: information from the internet (feedback: "the agent should search the web").
///   - GetGameRequirements: official PC requirements from the Steam Store API (free, no key).
///   - SearchWeb: encyclopedic facts from the Wikipedia API (free, no key, CC BY-SA 4.0).
/// Both are read-only and idempotent, so transient failures (timeout, 5xx, 429) are retried once.
/// Errors come back as a structured result (Error field), never as an exception to the model.
/// </summary>
public sealed partial class WebTools
{
    private const int MaxRetries = 1;
    private readonly int _maxExtractChars; // compact: 900 chars (~225 tokens) per page (criterion 6)
    private readonly HttpClient _http;
    private readonly PerformanceIndex _perf;

    public WebTools(PerformanceIndex perf, HttpClient? http = null, int timeoutSeconds = 8, int maxExtractChars = 900)
    {
        _perf = perf;
        _maxExtractChars = maxExtractChars;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
        // Generic client name only - no user data in headers (privacy).
        if (!_http.DefaultRequestHeaders.UserAgent.Any())
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("PcBuilderAgent/1.0 (university project)");
    }

    public sealed record GameRequirements(
        string? Game, string? Source, string? Minimum, string? Recommended,
        int? MinGpuScore, int? RecommendedGpuScore, int? MinCpuScore, int? RecommendedCpuScore,
        int? RecommendedRamGb, int? StorageGb, string? Note, string? Error,
        int? TargetGpuScore = null, int? TargetCpuScore = null, string? TargetNote = null);

    public sealed record WebResult(string Title, string Url, string Extract);

    public sealed record WebSearchResult(string Source, string License, List<WebResult> Results, string? Error);

    [Description("Official PC requirements of a game from the Steam store (internet). Returns min/recommended text and TargetGpuScore/TargetCpuScore to pass to PlanBuildWithinBudget as minGpuScore/minCpuScore.")]
    public async Task<GameRequirements> GetGameRequirementsAsync(
        [Description("Game name, e.g. 'Cyberpunk 2077'")] string gameName)
    {
        if (string.IsNullOrWhiteSpace(gameName) || gameName.Length > 100)
            return Fail("gameName must be 1-100 characters.");

        try
        {
            var search = await GetJsonAsync($"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(gameName)}&l=english&cc=ro");
            var items = search.RootElement.GetProperty("items");
            if (items.GetArrayLength() == 0) return Fail($"No Steam game found for '{gameName}'. Ask the user for the exact title.");

            // Prefer an exact title match, else the first hit (Steam ranks by relevance).
            var hit = items.EnumerateArray().FirstOrDefault(i => string.Equals(i.GetProperty("name").GetString(), gameName, StringComparison.OrdinalIgnoreCase));
            if (hit.ValueKind == JsonValueKind.Undefined) hit = items[0];
            var appId = hit.GetProperty("id").GetInt32();
            var name = hit.GetProperty("name").GetString();

            var details = await GetJsonAsync($"https://store.steampowered.com/api/appdetails?appids={appId}&l=english");
            var data = details.RootElement.GetProperty(appId.ToString());
            if (!data.GetProperty("success").GetBoolean() ||
                !data.GetProperty("data").TryGetProperty("pc_requirements", out var req) || req.ValueKind != JsonValueKind.Object)
                return Fail($"Steam has no PC requirements for '{name}'.");

            var min = Clean(req.TryGetProperty("minimum", out var m) ? m.GetString() : null);
            var rec = Clean(req.TryGetProperty("recommended", out var r) ? r.GetString() : null);
            // Score from the named model; else an estimate from the generic spec ("1 GB video card", "4 CPU threads").
            var gpuMin = _perf.RequiredScore(Line(min, "Graphics"), "gpu") ?? EstimateGpu(Line(min, "Graphics"));
            var gpuRecOnly = _perf.RequiredScore(Line(rec, "Graphics"), "gpu") ?? EstimateGpu(Line(rec, "Graphics"));
            var cpuMin = _perf.RequiredScore(Line(min, "Processor"), "cpu") ?? EstimateCpu(Line(min, "Processor"));
            var cpuRecOnly = _perf.RequiredScore(Line(rec, "Processor"), "cpu") ?? EstimateCpu(Line(rec, "Processor"));
            var gpuRec = gpuRecOnly ?? gpuMin;
            var cpuRec = cpuRecOnly ?? cpuMin;

            // Target for the build = recommended spec. If only a minimum is published, 1.5x minimum (smooth play,
            // not just "it starts"). The planner then picks the cheapest build that meets it (no overkill).
            var onlyMin = gpuRecOnly is null && cpuRecOnly is null;
            int? Target(int? rec2, int? min2) => rec2 is not null && !onlyMin ? rec2 : min2 is { } x ? (int)Math.Round(x * 1.5) : null;
            var tGpu = Target(gpuRecOnly, gpuMin);
            var tCpu = Target(cpuRecOnly, cpuMin);
            var tNote = onlyMin
                ? "Only minimum requirements published; target = 1.5x minimum for smooth play."
                : "Target = recommended requirements.";

            return new GameRequirements(name, $"https://store.steampowered.com/app/{appId}",
                Short(min), Short(rec), gpuMin, gpuRec, cpuMin, cpuRec,
                Gb(Line(rec, "Memory") ?? Line(min, "Memory")), Gb(Line(rec, "Storage") ?? Line(min, "Storage")),
                gpuRec is null || cpuRec is null ? "Some required parts could not be scored; compare them manually." : null, null,
                tGpu, tCpu, tNote);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return Fail($"Steam unavailable ({ex.GetType().Name}). Tell the user and continue without game data.");
        }

        static GameRequirements Fail(string error) => new(null, null, null, null, null, null, null, null, null, null, null, error);
    }

    [Description("Search the internet (Wikipedia) for hardware facts not in the knowledge base, e.g. a GPU's architecture or release year. Cite the returned URL.")]
    public async Task<WebSearchResult> SearchWebAsync(
        [Description("Short query, e.g. 'GeForce RTX 50 series'")] string query,
        [Description("Pages to return (1-3, default 2)")] int maxResults = 2)
    {
        const string source = "Wikipedia (en)", license = "CC BY-SA 4.0";
        if (string.IsNullOrWhiteSpace(query) || query.Length > 150)
            return new(source, license, [], "query must be 1-150 characters.");
        maxResults = Math.Clamp(maxResults, 1, 3);

        try
        {
            var search = await GetJsonAsync($"https://en.wikipedia.org/w/api.php?action=query&list=search&format=json&srlimit={maxResults}&srsearch={Uri.EscapeDataString(query)}");
            var titles = search.RootElement.GetProperty("query").GetProperty("search").EnumerateArray()
                .Select(s => s.GetProperty("title").GetString()!).ToList();
            if (titles.Count == 0) return new(source, license, [], $"No results for '{query}'.");

            var extracts = await GetJsonAsync("https://en.wikipedia.org/w/api.php?action=query&prop=extracts&exintro=1&explaintext=1&format=json&redirects=1&titles="
                + Uri.EscapeDataString(string.Join('|', titles)));
            var results = extracts.RootElement.GetProperty("query").GetProperty("pages").EnumerateObject()
                .Select(p => p.Value)
                .Where(p => p.TryGetProperty("extract", out _))
                .Select(p =>
                {
                    var title = p.GetProperty("title").GetString()!;
                    var text = p.GetProperty("extract").GetString() ?? "";
                    return new WebResult(title, "https://en.wikipedia.org/wiki/" + Uri.EscapeDataString(title.Replace(' ', '_')),
                        text.Length <= _maxExtractChars ? text : text[.._maxExtractChars] + "…");
                })
                .OrderBy(r => titles.IndexOf(r.Title) is var i && i < 0 ? 99 : i)
                .ToList();
            return new(source, license, results, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return new(source, license, [], $"Web search unavailable ({ex.GetType().Name}). Answer from the knowledge base and say so.");
        }
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>GET with one retry, only for transient errors (timeout, 429, 5xx). Both APIs are read-only.</summary>
    private async Task<JsonDocument> GetJsonAsync(string url)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var resp = await _http.GetAsync(url);
                if (attempt < MaxRetries && (resp.StatusCode == HttpStatusCode.TooManyRequests || (int)resp.StatusCode >= 500))
                {
                    await Task.Delay(500 * (attempt + 1));
                    continue;
                }
                resp.EnsureSuccessStatusCode();
                return await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
            }
            catch (TaskCanceledException) when (attempt < MaxRetries)
            {
                // timeout -> retry once
            }
        }
    }

    /// <summary>Steam returns HTML lists; turn them into "Label: value" lines.</summary>
    internal static string? Clean(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var text = Tags().Replace(html.Replace("<li>", "\n").Replace("<br>", "\n"), "");
        text = WebUtility.HtmlDecode(text);
        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(l => !l.StartsWith("Minimum", StringComparison.OrdinalIgnoreCase) && !l.StartsWith("Recommended", StringComparison.OrdinalIgnoreCase));
        return string.Join('\n', lines);
    }

    internal static string? Line(string? text, string label) =>
        text?.Split('\n').FirstOrDefault(l => l.StartsWith(label + ":", StringComparison.OrdinalIgnoreCase))?[(label.Length + 1)..].Trim();

    /// <summary>Keep only the hardware lines (drops legal notes, OS, DirectX) to save tokens.</summary>
    private static string? Short(string? text) => text is null ? null : string.Join("; ",
        new[] { "Processor", "Memory", "Graphics", "Storage" }.Select(l => Line(text, l) is { } v ? $"{l}: {v}" : null).OfType<string>());

    internal static int? Gb(string? text) => text is not null && GbRegex().Match(text) is { Success: true } m ? int.Parse(m.Groups[1].Value) : null;

    /// <summary>Generic GPU spec ("Video card must be 1 GB or more") -> rough score by VRAM (RTX 3060 = 100).</summary>
    internal static int? EstimateGpu(string? text) => Gb(text) switch
    {
        null => null,
        <= 1 => 25,
        <= 2 => 35,
        <= 4 => 45,
        <= 6 => 60,
        <= 8 => 80,
        _ => 100,
    };

    /// <summary>Generic CPU spec ("4 hardware CPU threads", "quad-core") -> rough score (Ryzen 5 5600 = 100).</summary>
    internal static int? EstimateCpu(string? text)
    {
        if (text is null) return null;
        var m = ThreadsRegex().Match(text);
        var n = m.Success ? int.Parse(m.Groups[1].Value) : text.Contains("quad", StringComparison.OrdinalIgnoreCase) ? 4 : text.Contains("dual", StringComparison.OrdinalIgnoreCase) ? 2 : 0;
        return n switch { 0 => null, <= 2 => 25, <= 4 => 35, <= 6 => 50, <= 8 => 65, _ => 80 };
    }

    [GeneratedRegex("<[^>]+>")] private static partial Regex Tags();
    [GeneratedRegex(@"(\d+)\s*GB", RegexOptions.IgnoreCase)] private static partial Regex GbRegex();
    [GeneratedRegex(@"(\d+)\s*(?:hardware\s+)?(?:CPU\s+)?(?:threads|cores)", RegexOptions.IgnoreCase)] private static partial Regex ThreadsRegex();
}
