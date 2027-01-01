using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Wzc.Foundation.Tests;

[TestClass]
public sealed class CongressIndexTests
{
    private static JsonNode Seed() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "congresses.v1.json")))!;

    [TestMethod]
    public void ProducesStablePublicSnapshot()
    {
        var seed = Seed();
        var result = CongressIndex.Read(seed.ToJsonString());
        Assert.AreEqual(13, result.Count);
        Assert.AreEqual("Singapore", result[^1].City);
        Assert.AreEqual("program", result[^1].Resources.Single().Kind);
        Assert.AreEqual("video-index", result[9].Resources.Single().Kind);
        Assert.AreEqual(2, result[1].Citations.Count);
        foreach (string key in new[] { "sources", "congresses", "resources", "details" })
        {
            seed[key] = new JsonArray(seed[key]!.AsArray().Reverse().Select(x => x!.DeepClone()).ToArray());
        }

        Assert.AreEqual(JsonSerializer.Serialize(result), JsonSerializer.Serialize(CongressIndex.Read(seed.ToJsonString())));
    }

    [TestMethod]
    public void RequiresEveryEditionBeforePublicationFiltering()
    {
        var seed = Seed();
        var congresses = seed["congresses"]!.AsArray();
        congresses.RemoveAt(0);
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
        seed["resources"]!.AsArray().Clear();
        congresses.Clear();
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    [DataRow("id")]
    [DataRow("edition")]
    [DataRow("year")]
    public void RejectsSwappedEditionIdentity(string field)
    {
        var seed = Seed();
        var first = seed["congresses"]![0]!;
        var second = seed["congresses"]![1]!;
        var original = first[field]!.DeepClone();
        first[field] = second[field]!.DeepClone();
        second[field] = original;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    public void RejectsSubstitutedEdition()
    {
        var seed = Seed();
        seed["congresses"]![0]!["edition"] = 14;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    public void RejectsDuplicateVersionInOtherwiseValidCatalogue()
    {
        string valid = Seed().ToJsonString();
        Assert.AreEqual(13, CongressIndex.Read(valid).Count);
        string duplicate = valid.Insert(1, "\"version\":1,");
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(duplicate));
    }

    [TestMethod]
    [DataRow("null")]
    [DataRow("{}")]
    public void RejectsMalformedCatalogue(string json) =>
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(json));

    [TestMethod]
    [DataRow("version", "2")]
    [DataRow("locale", "\"unknown\"")]
    [DataRow("corrections", "[{}]")]
    [DataRow("unexpected", "true")]
    public void RejectsUnsupportedInput(string key, string json)
    {
        var seed = Seed();
        seed[key] = JsonNode.Parse(json);
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    [DataRow("congresses", "year", "0")]
    [DataRow("congresses", "edition", "0")]
    [DataRow("congresses", "edition", "2")]
    [DataRow("congresses", "city", "\" \"")]
    [DataRow("congresses", "precision", "\"day\"")]
    [DataRow("congresses", "sourceIds", "[\"fezana-history\",\"fezana-history\"]")]
    [DataRow("congresses", "sourceIds", "[]")]
    [DataRow("congresses", "sourceIds", "[\"unknown\"]")]
    [DataRow("resources", "sourceId", "\"unknown\"")]
    [DataRow("resources", "congressId", "\"unknown\"")]
    public void RejectsBrokenRecords(string collection, string key, string json)
    {
        var seed = Seed();
        seed[collection]![0]![key] = JsonNode.Parse(json);
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    [DataRow("sources")]
    [DataRow("resources")]
    [DataRow("congresses")]
    public void RejectsRepeatedKeys(string key)
    {
        var seed = Seed();
        seed[key]!.AsArray().Add(seed[key]![0]!.DeepClone());
        Assert.ThrowsExactly<ArgumentException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    [DataRow("access", "restricted")]
    [DataRow("rights", "unknown")]
    [DataRow("linkHealth", "missing")]
    [DataRow("url", "relative")]
    [DataRow("url", "http://example.org")]
    [DataRow("url", "https://user@example.org")]
    public void ExcludesUnavailableCitationsAndLinkedResources(string key, string value)
    {
        var seed = Seed();
        seed["sources"]![0]![key] = value;
        seed["sources"]![3]![key] = value;
        var entry = CongressIndex.Read(seed.ToJsonString()).Single();
        Assert.AreEqual(13, entry.Edition);
        Assert.IsEmpty(entry.Resources);
    }

    [TestMethod]
    [DataRow("sources")]
    [DataRow("congresses")]
    [DataRow("resources")]
    [DataRow("details")]
    [DataRow("corrections")]
    public void RejectsNullElementsBeforeIndexing(string collection)
    {
        var seed = History();
        seed[collection]![0] = null;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    [DataRow("sources", "id")]
    [DataRow("congresses", "id")]
    [DataRow("resources", "id")]
    [DataRow("sources", "publisher")]
    public void RejectsMissingIdentifiersAndAttribution(string collection, string field)
    {
        foreach (string value in new[] { "", " \t " })
        {
            var seed = Seed();
            seed[collection]![0]![field] = value;
            Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
        }
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    public void RejectsInvalidCitationElements(string? citation)
    {
        var seed = Seed();
        seed["congresses"]![0]!["sourceIds"]![0] = citation;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    public void OmitsDraftAndUnverifiedContent()
    {
        var seed = Seed();
        seed["congresses"]![0]!["publication"] = "draft";
        seed["congresses"]![1]!["confidence"] = "unverified";
        seed["resources"]![0]!["publication"] = "draft";
        var result = CongressIndex.Read(seed.ToJsonString());
        Assert.AreEqual(11, result.Count);
        Assert.AreEqual(3, result[0].Edition);
        Assert.IsEmpty(result.Single(x => x.Edition == 10).Resources);
        Assert.IsEmpty(CongressIndex.Search(result, "1960"));
        Assert.IsEmpty(CongressIndex.Search(result, "", "video-index"));
    }

    [TestMethod]
    public void SnapshotMatchesPublicIndex()
    {
        var entries = CongressIndex.Read(Seed().ToJsonString());
        var snapshot = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "public.v1.json")));
        Assert.IsTrue(JsonNode.DeepEquals(snapshot, JsonSerializer.SerializeToNode(entries)));
        Assert.AreEqual(13, CongressIndex.Search(entries, "DIASPORA").Single().Edition);
        Assert.HasCount(1, CongressIndex.Search(entries, "Dubai").Single().Citations);
        Assert.IsEmpty(CongressIndex.Search(entries, "unlisted"));
        Assert.HasCount(13, CongressIndex.Search(entries, " "));
        Assert.HasCount(4, CongressIndex.Search(entries, " bombay "));
        Assert.AreEqual(10, CongressIndex.Search(entries, "VIDEO", "video-index").Single().Edition);
        Assert.AreEqual(13, CongressIndex.Search(entries, "2026", "session").Single().Edition);
        Assert.AreEqual(13, CongressIndex.Search(entries, "", "program").Single().Edition);
        Assert.IsEmpty(CongressIndex.Search(entries, "Dubai", "program"));
    }

    [TestMethod]
    [DataRow("details")]
    [DataRow("corrections")]
    public void RejectsDuplicateHistoryIds(string key)
    {
        var seed = History();
        seed[key]!.AsArray().Add(seed[key]![0]!.DeepClone());
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    private static JsonNode History()
    {
        var seed = Seed();
        var details = seed["details"]!.AsArray();
        foreach (var (id, kind, parent) in new[]
        {
            ("a", "answer", "q"),
            ("q", "question", "session-east"),
            ("s", "speaker", "session-east"),
            ("r", "resolution", "wzc-13"),
        })
        {
            var row = details[0]!.DeepClone();
            row["id"] = id;
            row["kind"] = kind;
            row["parentId"] = parent;
            details.Add(row);
        }

        seed["corrections"]!.AsArray().Add(JsonNode.Parse("""
            {"id":"fix","targetId":"a","date":"2026-12-31","note":"Fixture clarification","sourceId":"gczt-list","publication":"published"}
            """));
        return seed;
    }

    [TestMethod]
    public void ResolvesOutOfOrderRelationsAndProtectsHistory()
    {
        var seed = History();
        CongressIndex.Entry Last() => CongressIndex.Read(seed.ToJsonString())[^1];
        Assert.AreEqual(8, Last().Details.Count);
        Assert.AreEqual("fix", Last().Corrections.Single().Id);
        seed["corrections"]![0]!["publication"] = "draft";
        Assert.IsEmpty(Last().Corrections);
        seed["corrections"]![0]!["publication"] = "published";
        seed["sources"]![1]!["access"] = "private";
        Assert.IsEmpty(Last().Corrections);
        seed["sources"]![1]!["access"] = "public";
        seed["details"]![0]!["publication"] = "draft";
        Assert.IsEmpty(Last().Corrections);
        Assert.AreEqual(2, Last().Details.Count);
        seed["details"]![0]!["publication"] = "published";
        seed["details"]![0]!["evidence"] = "unverified";
        Assert.AreEqual(2, Last().Details.Count);
        seed["details"]![0]!["evidence"] = "fact";
        seed["sources"]![3]!["access"] = "private";
        Assert.HasCount(1, Last().Details);
    }

    [TestMethod]
    [DataRow("details", "id", " ")]
    [DataRow("details", "id", "wzc-01")]
    [DataRow("details", "kind", "other")]
    [DataRow("details", "text", " ")]
    [DataRow("details", "sourceId", "missing")]
    [DataRow("details", "parentId", "q")]
    [DataRow("details", "evidence", "guess")]
    [DataRow("details", "evidence", "")]
    [DataRow("resources", "kind", " ")]
    [DataRow("sources", "checkedOn", "0001-01-01")]
    [DataRow("corrections", "date", "0001-01-01")]
    [DataRow("corrections", "targetId", "missing")]
    [DataRow("corrections", "sourceId", "missing")]
    [DataRow("corrections", "note", " ")]
    public void RejectsInvalidMetadata(string collection, string field, string value)
    {
        var seed = History();
        seed[collection]![0]![field] = value;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }

    [TestMethod]
    [DataRow(1, "wzc-13")]
    [DataRow(2, "q")]
    public void PermitsOtherValidParents(int index, string parent)
    {
        var seed = History();
        seed["details"]![index]!["parentId"] = parent;
        Assert.AreEqual(8, CongressIndex.Read(seed.ToJsonString())[^1].Details.Count);
    }

    [TestMethod]
    [DataRow(1, "q")]
    [DataRow(2, "claim-east")]
    [DataRow(2, "missing")]
    [DataRow(4, "wzc-13")]
    [DataRow(5, "wzc-13")]
    [DataRow(6, "wzc-13")]
    public void RejectsInvalidParents(int index, string parent)
    {
        var seed = History();
        seed["details"]![index]!["parentId"] = parent;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.Read(seed.ToJsonString()));
    }
}
