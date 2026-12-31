using System.Diagnostics;
using System.Diagnostics.Metrics;
using Xunit;

namespace Wzc.Foundation.Tests;

public sealed class ArchiveTelemetryTests
{
    [Theory]
    [InlineData(ArchiveOperation.Validation, "archive.validate")]
    [InlineData(ArchiveOperation.Retrieval, "archive.retrieve")]
    public void Start_UsesOnlyBoundedOperationNames(ArchiveOperation operation, string expected)
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ArchiveTelemetry.InstrumentationName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = ArchiveTelemetry.Start(operation);

        Assert.NotNull(activity);
        Assert.Equal(expected, activity.OperationName);
        Assert.Equal(ActivityKind.Internal, activity.Kind);
        Assert.Empty(activity.TagObjects);
    }

    [Fact]
    public void Start_WithoutListener_DoesNotRequireAnExporter()
    {
        using var activity = ArchiveTelemetry.Start(ArchiveOperation.Validation);
        Assert.Null(activity);
    }

    [Theory]
    [InlineData(ArchiveOperation.Validation, true, "archive.validate", "success")]
    [InlineData(ArchiveOperation.Retrieval, false, "archive.retrieve", "failure")]
    public void RecordOutcome_EmitsOnlyBoundedTags(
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

        var measurement = Assert.Single(measurements);
        Assert.Equal(1L, measurement.Value);
        Assert.Equal(
            new[]
            {
                new KeyValuePair<string, object?>("wzc.operation", expectedName),
                new KeyValuePair<string, object?>("wzc.outcome", expectedOutcome),
            },
            measurement.Tags);
    }

    [Fact]
    public void UnknownOperations_AreRejectedBeforeEmission()
    {
        const ArchiveOperation unknown = (ArchiveOperation)999;
        Assert.Throws<ArgumentOutOfRangeException>(() => ArchiveTelemetry.Start(unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() => ArchiveTelemetry.RecordOutcome(unknown, true));
    }
}
