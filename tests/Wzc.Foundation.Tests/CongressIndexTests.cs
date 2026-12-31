using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Wzc.Foundation.Tests;

public sealed class CongressIndexTests
{
    private static JsonNode Seed() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "congresses.v1.json")))!;

    [Fact]
    public void ProducesStablePublicSnapshot()
    {
        var seed = Seed();
        var result = CongressIndex.Read(seed.ToJsonString());
        Assert.Equal(13, result.Count);
        Assert.Equal("Singapore", result[^1].City);
        Assert.Equal("program", Assert.Single(result[^1].Resources).Kind);
        Assert.Equal("video-index", Assert.Single(result[9].Resources).Kind);
        Assert.Equal(2, result[1].Citations.Count);
        foreach (string key in new[] { "sources", "congresses", "resources" })
        {
            seed[key] = new JsonArray(seed[key]!.AsArray().Reverse().Select(x => x!.DeepClone()).ToArray());
        }

        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(CongressIndex.Read(seed.ToJsonString())));
    }

    [Fact]
    public void RequiresEveryEditionBeforePublicationFiltering()
    {
        var seed = Seed();
        var congresses = seed["congresses"]!.AsArray();
        congresses.RemoveAt(0);
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
        seed["resources"]!.AsArray().Clear();
        congresses.Clear();
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Theory]
    [InlineData("id")]
    [InlineData("edition")]
    [InlineData("year")]
    public void RejectsSwappedEditionIdentity(string field)
    {
        var seed = Seed();
        var first = seed["congresses"]![0]!;
        var second = seed["congresses"]![1]!;
        var original = first[field]!.DeepClone();
        first[field] = second[field]!.DeepClone();
        second[field] = original;
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Fact]
    public void RejectsSubstitutedEdition()
    {
        var seed = Seed();
        seed["congresses"]![0]!["edition"] = 14;
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Fact]
    public void RejectsDuplicateVersionInOtherwiseValidCatalogue()
    {
        string valid = Seed().ToJsonString();
        Assert.Equal(13, CongressIndex.Read(valid).Count);
        string duplicate = valid.Insert(1, "\"version\":1,");
        Assert.Throws<JsonException>(() => CongressIndex.Read(duplicate));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    public void RejectsMalformedCatalogue(string json) =>
        Assert.Throws<JsonException>(() => CongressIndex.Read(json));

    [Theory]
    [InlineData("version", "2")]
    [InlineData("locale", "\"unknown\"")]
    [InlineData("corrections", "[{}]")]
    [InlineData("unexpected", "true")]
    public void RejectsUnsupportedInput(string key, string json)
    {
        var seed = Seed();
        seed[key] = JsonNode.Parse(json);
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Theory]
    [InlineData("congresses", "year", "0")]
    [InlineData("congresses", "edition", "0")]
    [InlineData("congresses", "edition", "2")]
    [InlineData("congresses", "city", "\" \"")]
    [InlineData("congresses", "precision", "\"day\"")]
    [InlineData("congresses", "sourceIds", "[\"fezana-history\",\"fezana-history\"]")]
    [InlineData("resources", "kind", "\" \"")]
    [InlineData("congresses", "sourceIds", "[]")]
    [InlineData("congresses", "sourceIds", "[\"unknown\"]")]
    [InlineData("resources", "sourceId", "\"unknown\"")]
    [InlineData("resources", "congressId", "\"unknown\"")]
    public void RejectsBrokenRecords(string collection, string key, string json)
    {
        var seed = Seed();
        seed[collection]![0]![key] = JsonNode.Parse(json);
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Theory]
    [InlineData("sources")]
    [InlineData("resources")]
    [InlineData("congresses")]
    public void RejectsRepeatedKeys(string key)
    {
        var seed = Seed();
        seed[key]!.AsArray().Add(seed[key]![0]!.DeepClone());
        Assert.Throws<ArgumentException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Theory]
    [InlineData("access", "restricted")]
    [InlineData("rights", "unknown")]
    [InlineData("linkHealth", "missing")]
    [InlineData("url", "relative")]
    [InlineData("url", "http://example.org")]
    [InlineData("url", "https://user@example.org")]
    public void ExcludesUnavailableCitationsAndLinkedResources(string key, string value)
    {
        var seed = Seed();
        seed["sources"]![0]![key] = value;
        seed["sources"]![3]![key] = value;
        var entry = Assert.Single(CongressIndex.Read(seed.ToJsonString()));
        Assert.Equal(13, entry.Edition);
        Assert.Empty(entry.Resources);
    }

    [Theory]
    [InlineData("sources")]
    [InlineData("congresses")]
    [InlineData("resources")]
    public void RejectsNullElementsBeforeIndexing(string collection)
    {
        var seed = Seed();
        seed[collection]![0] = null;
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Theory]
    [InlineData("sources", "id")]
    [InlineData("congresses", "id")]
    [InlineData("resources", "id")]
    [InlineData("sources", "publisher")]
    public void RejectsMissingIdentifiersAndAttribution(string collection, string field)
    {
        foreach (string value in new[] { "", " \t " })
        {
            var seed = Seed();
            seed[collection]![0]![field] = value;
            Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void RejectsInvalidCitationElements(string? citation)
    {
        var seed = Seed();
        seed["congresses"]![0]!["sourceIds"]![0] = citation;
        Assert.Throws<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [Fact]
    public void OmitsDraftAndUnverifiedContent()
    {
        var seed = Seed();
        seed["congresses"]![0]!["publication"] = "draft";
        seed["congresses"]![1]!["confidence"] = "unverified";
        seed["resources"]![0]!["publication"] = "draft";
        var result = CongressIndex.Read(seed.ToJsonString());
        Assert.Equal(11, result.Count);
        Assert.Equal(3, result[0].Edition);
        Assert.Empty(result.Single(x => x.Edition == 10).Resources);
    }
}
