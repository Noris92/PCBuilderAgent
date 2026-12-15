namespace PcBuilder.Agent.Tests;

/// <summary>Catalog search on the real catalog (Data/catalog.json, PC Garage prices).</summary>
public class CatalogTests
{
    private readonly PcBuilder.Agent.Tools.CatalogTools _sut = TestHelpers.Catalog();

    [Fact]
    public async Task Search_ReturnsOnlyRequestedCategory()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["GPU"], limit: 10))["GPU"];
        Assert.NotEmpty(r);
        Assert.All(r, c => Assert.StartsWith("gpu-", c.Id));
    }

    [Fact]
    public async Task Search_SeveralCategoriesInOneCall()
    {
        var r = await _sut.SearchComponentsCatalogAsync(["CPU", "Motherboard", "RAM", "GPU", "SSD", "PSU", "Case", "Cooler"]);
        Assert.Equal(8, r.Count);
        Assert.All(r.Values, list => Assert.NotEmpty(list));
    }

    [Fact]
    public async Task Search_FiltersBySocket()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["Motherboard"], socket: "AM5", limit: 10))["Motherboard"];
        Assert.Equal(10, r.Count); // 10 AM5 boards (limit is clamped to 10)
        Assert.All(r, c => Assert.Contains("AM5", c.KeySpecs));
    }

    [Fact]
    public async Task SocketFilter_DoesNotHideCategoriesWithoutSocket()
    {
        var r = await _sut.SearchComponentsCatalogAsync(["CPU", "RAM", "SSD"], socket: "AM5", memoryType: "DDR5", cpuBrand: "AMD");
        Assert.All(r["CPU"], c => Assert.Contains("AM5", c.KeySpecs));
        Assert.All(r["RAM"], c => Assert.Contains("DDR5", c.KeySpecs));
        Assert.NotEmpty(r["SSD"]); // cpuBrand applies only to CPUs
    }

    [Fact]
    public async Task Search_FiltersByMaxPrice()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["GPU"], maxPriceRon: 5000, limit: 10))["GPU"];
        Assert.NotEmpty(r);
        Assert.All(r, c => Assert.True(c.PriceRon <= 5000));
    }

    [Fact]
    public async Task Search_FiltersByBrand()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["CPU"], cpuBrand: "intel", limit: 10))["CPU"];
        Assert.Equal(10, r.Count); // 10 Intel CPUs
    }

    [Fact]
    public async Task Search_SpreadsResultsOverPriceRange()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["GPU"]))["GPU"]; // default 3
        Assert.Equal(3, r.Count);
        Assert.Equal("gpu-rtx3050-6", r[0].Id); // cheapest
        Assert.Equal("gpu-rtx5090", r[^1].Id); // most expensive
    }

    [Fact]
    public async Task Search_Limit1_ReturnsBestUnderPriceCap()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["GPU"], maxPriceRon: 5000, limit: 1))["GPU"];
        Assert.Equal("gpu-rtx5070", Assert.Single(r).Id); // 4,989.99 RON
    }

    [Fact]
    public async Task Search_PrefersInStock()
    {
        var r = (await _sut.SearchComponentsCatalogAsync(["Case"], limit: 10))["Case"];
        Assert.All(r, c => Assert.True(c.InStock)); // 14 in stock, so the out-of-stock case is left out
    }

    [Fact]
    public async Task Search_ClampsLimit()
    {
        Assert.Single((await _sut.SearchComponentsCatalogAsync(["GPU"], limit: 0))["GPU"]);
    }

    [Fact]
    public async Task UnreachableApi_FallsBackToSnapshot()
    {
        var sut = TestHelpers.Catalog(new() { ["Catalog:ApiBaseUrl"] = "http://127.0.0.1:9/" });
        var r = await sut.SearchComponentsCatalogAsync(["CPU"], limit: 20); // clamped to 10
        Assert.Equal(10, r["CPU"].Count);
    }
}

public class CatalogBrandBugTests
{
    [Fact]
    public async Task GpuBrandNvidia_DoesNotHideCpus()
    {
        // Regression: a shared "brand" filter set to NVIDIA used to return zero CPUs.
        var r = await TestHelpers.Catalog().SearchComponentsCatalogAsync(["CPU", "GPU"], gpuBrand: "NVIDIA");
        Assert.NotEmpty(r["CPU"]);
        Assert.All(r["GPU"], g => Assert.Contains("RTX", g.Name));
    }
}
