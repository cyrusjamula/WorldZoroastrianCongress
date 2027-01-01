using Bunit;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Wzc.Web;

namespace Wzc.Foundation.Tests;

[TestClass]
public sealed class CatalogueTests
{
    [TestMethod]
    public async Task BrowserHostRejectsServerExecution()
    {
        await Assert.ThrowsExactlyAsync<PlatformNotSupportedException>(() => ArchiveHost.Main([]));
    }

    [TestMethod]
    public void AllowsPartialPublishedNavigation()
    {
        var entries = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "public.v1.json")))!.AsArray();
        entries.RemoveAt(0);
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entries.ToJsonString()));
        Assert.HasCount(12, ArchiveHost.ReadSnapshot(input));
    }

    [TestMethod]
    [DataRow("zero")]
    [DataRow("unknown")]
    [DataRow("year")]
    [DataRow("duplicate")]
    [DataRow("unsafe")]
    public void RejectsBrokenNavigation(string fault)
    {
        var entries = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "public.v1.json")))!.AsArray();
        if (fault == "zero")
        {
            entries[0]!["Edition"] = 0;
        }
        else if (fault == "unknown")
        {
            entries[0]!["Edition"] = 14;
        }
        else if (fault == "year")
        {
            entries[1]!["Year"] = 1960;
        }
        else if (fault == "duplicate")
        {
            entries[1]!["Edition"] = entries[0]!["Edition"]!.GetValue<int>();
        }
        else
        {
            entries[0]!["Id"] = "../outside";
        }

        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entries.ToJsonString()));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => ArchiveHost.ReadSnapshot(input));
    }

    [TestMethod]
    [DataRow("City", " ")]
    [DataRow("Access", "restricted")]
    [DataRow("Url", "http://example.org")]
    [DataRow("Url", "relative")]
    [DataRow("Url", "https://user@example.org/")]
    public void RejectsMissingCityAndIneligibleCitations(string field, string value)
    {
        var entries = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "public.v1.json")))!.AsArray();
        var target = field == "City" ? entries[0]! : entries[0]!["Citations"]![0]!;
        target[field] = value;
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entries.ToJsonString()));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => ArchiveHost.ReadSnapshot(input));
    }

    [TestMethod]
    [DataRow("null")]
    [DataRow("[]")]
    [DataRow("[null]")]
    public void RejectsInvalidSnapshots(string json)
    {
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => ArchiveHost.ReadSnapshot(input));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RequiresUniqueCitedEntries(bool duplicate)
    {
        var entries = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "public.v1.json")))!.AsArray();
        if (duplicate)
        {
            entries.Add(entries[0]!.DeepClone());
        }
        else
        {
            entries[0]!["Citations"] = new System.Text.Json.Nodes.JsonArray();
        }

        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(entries.ToJsonString()));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => ArchiveHost.ReadSnapshot(input));
    }

    [TestMethod]
    public async Task PartialCatalogueOnlyOffersAvailableMaterialFilters()
    {
        await using var context = new BunitContext();
        using var input = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "public.v1.json"));
        var entries = ArchiveHost.ReadSnapshot(input);
        context.Services.AddSingleton(entries.Where(e => e.Resources.Count == 0 && e.Details.Count == 0).ToArray());
        var page = context.Render<Catalogue>();
        Assert.HasCount(1, page.FindAll("select[aria-label='Filter by material'] option"));
    }

    [TestMethod]
    public async Task SearchFilterAndResetRenderPublishedRecords()
    {
        await using var context = new BunitContext();
        var roots = new RootComponentMappingCollection();
        ArchiveHost.Configure(context.Services, roots);
        Assert.HasCount(1, roots);
        var page = context.Render<Catalogue>();
        var sort = page.Find("select[aria-label=\"Sort congresses\"]");
        sort.Change("early");
        Assert.Contains("1960", page.Find("li").TextContent);
        sort.Change("city");
        Assert.Contains("Bombay", page.Find("li").TextContent);
        page.Find("input").Input("Singapore");
        Assert.Contains("1 congress found", page.Markup);
        Assert.Contains("· Programme · Sessions", page.Find("li").TextContent);
        page.Find("button").Click();
        Assert.HasCount(13, page.FindAll("li"));
        page.Find("input").Input("Bombay");
        Assert.HasCount(4, page.FindAll("li"));
        page.Find("select[aria-label=\"Filter by material\"]").Change("program");
        Assert.IsEmpty(page.FindAll("li"));
        page.Find("input").Input("");
        var filter = page.Find("select[aria-label=\"Filter by material\"]");
        Assert.HasCount(4, filter.QuerySelectorAll("option"));
        filter.Change("video-index");
        Assert.Contains("Playback", page.Markup);
        filter.Change("session");
        Assert.Contains("Scheduled", page.Markup);
        page.Find("button").Click();
        Assert.HasCount(13, page.FindAll("li"));
    }
}
