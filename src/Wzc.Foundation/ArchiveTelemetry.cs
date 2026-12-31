using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Wzc.Foundation;

/// <summary>Bounded operation names for archive boundaries.</summary>
public enum ArchiveOperation
{
    Validation,
    Retrieval,
}

/// <summary>OpenTelemetry-compatible instruments. No exporter is registered here.</summary>
public static class ArchiveTelemetry
{
    public const string InstrumentationName = "Wzc.Archive";

    private static readonly ActivitySource Source = new(InstrumentationName);
    private static readonly Meter Meter = new(InstrumentationName);
    private static readonly Counter<long> Outcomes = Meter.CreateCounter<long>("wzc.archive.operations");

    public static Activity? Start(ArchiveOperation operation) =>
        Source.StartActivity(OperationName(operation), ActivityKind.Internal);

    public static void RecordOutcome(ArchiveOperation operation, bool succeeded)
    {
        Outcomes.Add(1,
            new KeyValuePair<string, object?>("wzc.operation", OperationName(operation)),
            new KeyValuePair<string, object?>("wzc.outcome", succeeded ? "success" : "failure"));
    }

    private static string OperationName(ArchiveOperation operation) => operation switch
    {
        ArchiveOperation.Validation => "archive.validate",
        ArchiveOperation.Retrieval => "archive.retrieve",
        _ => throw new ArgumentOutOfRangeException(nameof(operation)),
    };
}
