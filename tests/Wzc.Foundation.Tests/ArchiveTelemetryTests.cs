using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DoNotParallelize]

namespace Wzc.Foundation.Tests;

[TestClass]
public sealed class ArchiveTelemetryTests
{
    [TestMethod]
    [DataRow(ArchiveOperation.Validation, "archive.validate")]
    [DataRow(ArchiveOperation.Retrieval, "archive.retrieve")]
    public void StartUsesOnlyBoundedOperationNames(ArchiveOperation operation, string expected)
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ArchiveTelemetry.InstrumentationName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = ArchiveTelemetry.Start(operation);

        Assert.IsNotNull(activity);
        Assert.AreEqual(expected, activity.OperationName);
        Assert.AreEqual(ActivityKind.Internal, activity.Kind);
        Assert.IsEmpty(activity.TagObjects);
    }

    [TestMethod]
    public void StartWithoutListenerDoesNotRequireAnExporter()
    {
        using var activity = ArchiveTelemetry.Start(ArchiveOperation.Validation);
        Assert.IsNull(activity);
    }

    [TestMethod]
    [DataRow(ArchiveOperation.Validation, true, "archive.validate", "success")]
    [DataRow(ArchiveOperation.Retrieval, false, "archive.retrieve", "failure")]
    public void RecordOutcomeEmitsOnlyBoundedTags(
        ArchiveOperation operation, bool succeeded, string expectedName, string expectedOutcome)
    {
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, current) =>
        {
            if (instrument.Meter.Name == ArchiveTelemetry.InstrumentationName &&
                instrument.Name == "wzc.archive.operations")
            {
                current.EnableMeasurementEvents(instrument);
            }
        };
        var measurements = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            measurements.Add((value, tags.ToArray())));
        listener.Start();

        ArchiveTelemetry.RecordOutcome(operation, succeeded);

        var measurement = measurements.Single();
        Assert.AreEqual(1L, measurement.Value);
        CollectionAssert.AreEqual(
            new[]
            {
                new KeyValuePair<string, object?>("wzc.operation", expectedName),
                new KeyValuePair<string, object?>("wzc.outcome", expectedOutcome),
            },
            measurement.Tags);
    }

    [TestMethod]
    public void CatalogueReportsOnlyBoundedOutcomesForActualOperations()
    {
        using var listener = new MeterListener();
        var outcomes = new List<string>();
        listener.InstrumentPublished = (instrument, current) =>
        {
            if (instrument.Meter.Name == ArchiveTelemetry.InstrumentationName)
            {
                current.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
            outcomes.Add(string.Join(",", tags.ToArray().Select(tag => $"{tag.Key}={tag.Value}"))));
        listener.Start();

        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => CongressIndex.Read("private payload"));
        Assert.IsEmpty(CongressIndex.Search([], "private query"));

        Assert.HasCount(2, outcomes);
        Assert.AreEqual("wzc.operation=archive.validate,wzc.outcome=failure", outcomes[0]);
        Assert.AreEqual("wzc.operation=archive.retrieve,wzc.outcome=success", outcomes[1]);
    }

    [TestMethod]
    public void UnknownOperationsAreRejectedBeforeEmission()
    {
        const ArchiveOperation unknown = (ArchiveOperation)999;
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ArchiveTelemetry.Start(unknown));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ArchiveTelemetry.RecordOutcome(unknown, true));
    }
}
