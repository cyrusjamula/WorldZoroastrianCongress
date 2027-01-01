using System.Diagnostics.Metrics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Wzc.Foundation.Tests;

[TestClass]
public sealed class ImportTests
{
    private static string Baseline => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "congresses.v1.json"));

    private const string Example = """
        {
          "sources": [{"id":"example","publisher":"Example","url":"https://example.org/program",
            "checkedOn":"2027-01-01","access":"public","rights":"link-only","linkHealth":"page-found"}],
          "resources": [{"id":"programme","kind":"program","congressId":"wzc-12","sourceId":"example","publication":"published"}],
          "details": [{"id":"panel","kind":"session","parentId":"wzc-12","text":"Sample","sourceId":"example",
            "evidence":"fact","publication":"published"}],
          "corrections": [{"id":"revision","targetId":"panel","date":"2027-01-01","note":"Schedule revised",
            "sourceId":"example","publication":"published"}]
        }
        """;

    [TestMethod]
    public void PreviewCandidate()
    {
        string? path = Environment.GetEnvironmentVariable("WZC_IMPORT_FILE");
        string batch = path is null ? Example : File.ReadAllText(path);
        var preview = CongressIndex.PreviewImport(Baseline, batch);
        Assert.HasCount(13, preview);
        Console.WriteLine(FormattableString.Invariant($"Preview totals for all editions — resources {preview.Sum(e => e.Resources.Count)}, details {preview.Sum(e => e.Details.Count)}, corrections {preview.Sum(e => e.Corrections.Count)}"));
    }

    [TestMethod]
    public void ProjectsCorrectionsWithoutChangingBaseline()
    {
        var edition = CongressIndex.PreviewImport(Baseline, Example).Single(e => e.Edition == 12);
        Assert.AreEqual("programme", edition.Resources.Single(r => r.Id == "programme").Id);
        Assert.AreEqual("panel", edition.Details.Single(d => d.Id == "panel").Id);
        Assert.AreEqual("panel", edition.Corrections.Single(c => c.Id == "revision").TargetId);
        Assert.DoesNotContain("Schedule revised", Baseline);
    }

    [TestMethod]
    [DataRow("link-only", "permission-needed")]
    [DataRow("public\"", "restricted\"")]
    [DataRow("page-found", "unknown")]
    [DataRow("https://example.org/program", "relative")]
    [DataRow("https://example.org/program", "https://wzcsg26.com/")]
    [DataRow("published", "draft")]
    [DataRow("programme", "session-east")]
    [DataRow("targetId\":\"panel", "targetId\":\"unknown")]
    public void RejectsIneligibleBatch(string before, string after)
    {
        string batch = Example.Replace(before, after, StringComparison.Ordinal);
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(Baseline, batch));
    }

    [TestMethod]
    public void RejectsDuplicatesAndMissingInputs()
    {
        const string duplicate = """
            {"sources":[],"details":[],"corrections":[],"resources":[{"id":"other","kind":"program",
            "congressId":"wzc-13","sourceId":"singapore-program","publication":"published"}]}
            """;
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(Baseline, duplicate));
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport("null", Example));
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(Baseline, "null"));
    }

    [TestMethod]
    public void ExistingRelativeLinkDoesNotBlockEligibleAddition()
    {
        var baseline = Baseline.Replace("https://wzcsg26.com/program-schedule/", "relative", StringComparison.Ordinal);
        var preview = CongressIndex.PreviewImport(baseline, Example);
        Assert.IsTrue(preview.Any(e => e.Resources.Any(r => r.Id == "programme")));
        Assert.IsFalse(preview.Any(e => e.Resources.Any(r => r.Id == "wzc-13-program")));
    }

    [TestMethod]
    [DataRow("resources")]
    [DataRow("details")]
    [DataRow("corrections")]
    public void RejectsEachDraftIndependently(string collection)
    {
        var batch = JsonNode.Parse(Example)!;
        batch[collection]![0]!["publication"] = "draft";
        batch["corrections"]![0]!["targetId"] = "wzc-12";
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(Baseline, batch.ToJsonString()));
    }

    [TestMethod]
    [DataRow("details")]
    [DataRow("corrections")]
    public void RejectsHiddenBaselineReferences(string collection)
    {
        var baseline = JsonNode.Parse(Baseline)!;
        baseline["details"]!.AsArray().Single(d => d!["id"]!.GetValue<string>() == "session-east")!["publication"] = "draft";
        var batch = JsonNode.Parse(Example)!;
        var detail = batch["details"]![0]!;
        if (collection == "details")
        {
            detail["parentId"] = "session-east";
            detail["kind"] = "question";
            batch["corrections"]![0]!["targetId"] = "wzc-12";
        }
        else
        {
            batch["corrections"]![0]!["targetId"] = "session-east";
        }

        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(baseline.ToJsonString(), batch.ToJsonString()));
    }

    [TestMethod]
    public void RecordsOneOutcomeForEachCompleteImport()
    {
        using var listener = new MeterListener();
        var outcomes = new List<string>();
        listener.InstrumentPublished = (instrument, source) =>
        {
            if (instrument.Meter.Name == ArchiveTelemetry.InstrumentationName && instrument.Name == "wzc.archive.operations")
            {
                source.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
            outcomes.Add((string)tags.ToArray().Single(tag => tag.Key == "wzc.outcome").Value!));
        listener.Start();
        CongressIndex.PreviewImport(Baseline, Example);
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(Baseline, "{"));
        var duplicate = Example.Replace("https://example.org/program", "https://wzcsg26.com/", StringComparison.Ordinal);
        Assert.ThrowsExactly<JsonException>(() => CongressIndex.PreviewImport(Baseline, duplicate));
        Assert.AreEqual("success,failure,failure", string.Join(',', outcomes));
    }
}
