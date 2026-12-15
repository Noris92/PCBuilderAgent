using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PcBuilder.Agent.Models;
using Component = PcBuilder.Agent.Models.Component;

namespace PcBuilder.Agent.Tools;

/// <summary>Tool 1: SearchComponentsCatalog - price/stock lookup with local fallback.</summary>
public sealed class CatalogTools
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient? _http;
    private readonly List<Component> _snapshot;

    public CatalogTools(IConfiguration config)
    {
        var baseUrl = config["Catalog:ApiBaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            _http = new HttpClient
            {
                BaseAddress = new Uri(baseUrl),
                Timeout = TimeSpan.FromSeconds(config.GetValue("Catalog:TimeoutSeconds", 3)),
            };

            // >>> CHANGE ME (only if your catalog API needs auth): set the key with
            //     dotnet user-secrets set "Catalog:ApiKey" "<key>"
            // and adjust the header name below to whatever YOUR API expects.
            var key = config["Catalog:ApiKey"];
            if (!string.IsNullOrWhiteSpace(key))
                _http.DefaultRequestHeaders.Add("X-Api-Key", key);
        }

        var path = Path.Combine(AppContext.BaseDirectory, config["Catalog:LocalSnapshotPath"] ?? "Data/catalog.json");
        _snapshot = File.Exists(path)
            ? JsonSerializer.Deserialize<List<Component>>(File.ReadAllText(path), Json) ?? []
            : [];
    }

    // Token optimization (criterion 6): ONE call can search several categories, so the agent
    // needs 1 round-trip instead of 7. Each round-trip re-sends the whole prompt + tool list.
    [Description("Search parts with price/stock - for swaps and questions (a new build: use PlanBuildWithinBudget). Pass all needed categories at once.")]
    public async Task<Dictionary<string, List<ComponentDto>>> SearchComponentsCatalogAsync(
        [Description("Any of: CPU, Motherboard, RAM, GPU, SSD, PSU, Case, Cooler, Monitor, Keyboard, Mouse, Headset")] string[] categories,
        [Description("e.g. AM5, AM4, LGA1700")] string? socket = null,
        [Description("DDR4 or DDR5")] string? memoryType = null,
        [Description("CPU brand: AMD or Intel")] string? cpuBrand = null,
        [Description("GPU brand: NVIDIA, AMD or Intel")] string? gpuBrand = null,
        [Description("Max price per part, RON")] decimal? maxPriceRon = null,
        [Description("Results per category, spread cheap->expensive (default 3)")] int limit = 3)
    {
        var result = new Dictionary<string, List<ComponentDto>>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in categories.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var items = await FetchFromApiAsync(category) ?? _snapshot.Where(c => Eq(c.Category, category)).ToList();
            // Separate CPU and GPU brands: a single shared "brand" filter returned ZERO CPUs
            // when the agent passed brand "NVIDIA" (bug reported by the user).
            var brand = Eq(category, "CPU") ? cpuBrand : Eq(category, "GPU") ? gpuBrand : null;

            var matches = items
                .Where(c => socket is null || c.Socket is null || c.Socket.Contains(socket, StringComparison.OrdinalIgnoreCase))
                .Where(c => memoryType is null || c.MemoryType is null || Eq(c.MemoryType, memoryType))
                .Where(c => brand is null || Eq(c.Brand, brand))
                .Where(c => maxPriceRon is null || c.PriceRon <= maxPriceRon)
                .ToList();

            result[category] = Spread(matches, Math.Clamp(limit, 1, 10)).Select(ToDto).ToList();
        }
        return result;
    }

    /// <summary>
    /// Picks n in-stock parts evenly spread over the price range (cheapest ... most expensive),
    /// so the agent sees budget, mid and high options in one small result. With n = 1 it returns
    /// the most expensive part under the price cap ("best you can afford").
    /// Out-of-stock parts are only added at the end if there are not enough in stock.
    /// </summary>
    private static List<Component> Spread(List<Component> items, int n)
    {
        var inStock = items.Where(c => c.InStock).OrderBy(c => c.PriceRon).ToList();
        var picked = new List<Component>();
        if (inStock.Count <= n) picked.AddRange(inStock);
        else if (n == 1) picked.Add(inStock[^1]);
        else
            for (var i = 0; i < n; i++)
                picked.Add(inStock[(int)Math.Round(i * (inStock.Count - 1) / (double)(n - 1))]);

        picked.AddRange(items.Where(c => !c.InStock).OrderBy(c => c.PriceRon).Take(n - picked.Count));
        return picked;
    }

    /// <summary>The whole local catalog (used by the build planner, not exposed to the LLM).</summary>
    public IReadOnlyList<Component> All => _snapshot;

    /// <summary>Used by the compatibility checker and export (not exposed to the LLM).</summary>
    public Component? GetById(string id) => _snapshot.FirstOrDefault(c => Eq(c.Id, id));

    private async Task<List<Component>?> FetchFromApiAsync(string category)
    {
        if (_http is null) return null;
        try
        {
            // >>> CHANGE ME: match this route to your catalog API's real endpoint.
            var result = await _http.GetFromJsonAsync<List<Component>>($"components?category={Uri.EscapeDataString(category)}", Json);
            if (result is not null)
                foreach (var c in result.Where(r => GetById(r.Id) is null)) _snapshot.Add(c); // cache for later lookups
            return result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            Console.WriteLine($"[catalog] API unavailable ({ex.GetType().Name}), using local snapshot.");
            return null; // fallback (risk 3 in the proposal)
        }
    }

    private static ComponentDto ToDto(Component c)
    {
        var specs = string.Join(", ", new[]
        {
            c.Socket, c.MemoryType, c.FormFactor,
            c.TdpWatts is { } t ? $"{t}W TDP" : null,
            c.VramGb is { } v ? $"{v}GB VRAM" : null,
            c.LengthMm is { } l ? $"{l}mm" : null,
            c.PsuWatts is { } p ? $"{p}W" : null,
            c.CapacityGb is { } g ? (g >= 1000 ? $"{g / 1000.0:0.#}TB" : $"{g}GB") : null,
            c.IncludesCooler ? "stock cooler" : null,
            c.SizeInch is { } i ? $"{i}in" : null,
            c.Resolution,
            c.RefreshHz is { } hz ? $"{hz}Hz" : null,
        }.Where(s => !string.IsNullOrEmpty(s)));
        return new ComponentDto(c.Id, c.Name, c.PriceRon, c.InStock, specs);
    }

    private static bool Eq(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
