namespace PcBuilder.Agent.Models;

/// <summary>
/// One PC component. Fields that don't apply to a category stay null
/// (e.g. a GPU has LengthMm, a case has MaxGpuLengthMm).
/// Categories used: CPU, Motherboard, RAM, GPU, SSD, PSU, Case, Cooler.
/// </summary>
public sealed record Component
{
    public required string Id { get; init; }
    public required string Category { get; init; }
    public required string Name { get; init; }
    public string? Brand { get; init; }
    public decimal PriceRon { get; init; }
    public bool InStock { get; init; }
    public string? Url { get; init; }

    // Compatibility fields
    public string? Socket { get; init; }            // CPU, Motherboard, Cooler (comma list for coolers)
    public string? MemoryType { get; init; }        // RAM, Motherboard: DDR4 / DDR5
    public string? FormFactor { get; init; }        // Motherboard, PSU: ATX / mATX / ITX
    public string? SupportedFormFactors { get; init; } // Case: "ATX,mATX,ITX"
    public int? TdpWatts { get; init; }             // CPU, GPU
    public int? LengthMm { get; init; }             // GPU
    public int? MaxGpuLengthMm { get; init; }       // Case
    public int? HeightMm { get; init; }             // Cooler
    public int? MaxCoolerHeightMm { get; init; }    // Case
    public int? PsuWatts { get; init; }             // PSU
    public int? VramGb { get; init; }               // GPU
    public int? CapacityGb { get; init; }           // RAM, SSD (1TB = 1000)
    public bool IncludesCooler { get; init; }       // CPU: box version ships with a stock cooler

    // Monitor fields (extras: Monitor, Keyboard, Mouse, Headset use only name/price/link)
    public double? SizeInch { get; init; }
    public string? Resolution { get; init; }        // "1920x1080", "2560x1440", "3840x2160"
    public int? RefreshHz { get; init; }
}

/// <summary>
/// Compact projection sent to the LLM (saves tokens - criterion 6). No URL here: links are
/// returned only for the chosen parts, by CheckBuildCompatibility.
/// </summary>
public sealed record ComponentDto(string Id, string Name, decimal PriceRon, bool InStock, string? KeySpecs);
