using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Wzc.CoverageGate;
using Xunit;

namespace Wzc.Foundation.Tests;

public sealed class CoverageGateTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("wzc-gate-").FullName;
    private readonly JsonObject report = new();
    private readonly string reportPath;

    public CoverageGateTests()
    {
        reportPath = Path.Combine(root, "report.json");
        AddModule("Sample", 20);
    }

    public void Dispose()
    {
        Directory.Delete(root, true);
        GC.SuppressFinalize(this);
    }

    private static JsonObject CreateMethod(int count)
    {
        var lines = new JsonObject();
        var branches = new JsonArray();
        for (int i = 1; i <= count; i++)
        {
            lines.Add(i.ToString(CultureInfo.InvariantCulture), 1);
            branches.Add(new JsonObject
            {
                ["Line"] = i,
                ["Offset"] = 1,
                ["EndOffset"] = 2,
                ["Path"] = 0,
                ["Ordinal"] = i,
                ["Hits"] = 1,
            });
        }

        return new JsonObject { [nameof(Lines)] = lines, [nameof(Branches)] = branches };
    }

    private string AddFile(string module, string filename)
    {
        string path = Path.Combine(root, "src", module, filename);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "class Example {}");
        return path;
    }

    private void AddModule(string module, int count)
    {
        AddFile(module, module + ".csproj");
        string source = AddFile(module, "Example.cs");
        report.Add(module + ".dll", new JsonObject
        {
            [source] = new JsonObject { ["Example"] = new JsonObject { ["Run"] = CreateMethod(count) } },
        });
    }

    private JsonNode Method => report["Sample.dll"]![Path.Combine(root, "src", "Sample", "Example.cs")]!["Example"]!["Run"]!;
    private JsonNode Lines => Method[nameof(Lines)]!;
    private JsonArray Branches => Method[nameof(Branches)]!.AsArray();

    private int Run()
    {
        File.WriteAllText(reportPath, report.ToJsonString());
        return Program.Main([root, reportPath]);
    }

    [Fact]
    public void AcceptsMeasuredModulesAtThresholdAndIgnoresGeneratedOutput()
    {
        AddFile("Sample", Path.Combine("obj", "Generated.cs"));
        AddFile("Sample", Path.Combine("bin", "Generated.cs"));
        AddModule("Second", 80);
        Lines["1"] = 0;
        Branches[0]!["Hits"] = 0;
        Assert.Equal(0, Run());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectsAnyComponentBelowThresholdEvenWhenAggregatePasses(bool lineFailure)
    {
        AddModule("Second", 100);
        if (lineFailure)
        {
            Lines["1"] = 0;
            Lines["2"] = 0;
        }
        else
        {
            Branches[0]!["Hits"] = 0;
            Branches[1]!["Hits"] = 0;
        }

        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsMissingSourceAndEmptySourceDocuments()
    {
        string extra = AddFile("Sample", "Unmeasured.cs");
        Assert.Equal(1, Run());
        report["Sample.dll"]![extra] = new JsonObject { ["Example"] = new JsonObject { ["Run"] = CreateMethod(0) } };
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsEmptyBranchDenominator()
    {
        Branches.Clear();
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsMissingModuleWhenAnotherModuleIsValid()
    {
        AddModule("Second", 20);
        Assert.Equal(0, Run());
        report.Remove("Sample.dll");
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsExtraMeasuredModuleWithAllExpectedModulesPresent()
    {
        AddModule("Extra", 20);
        Assert.Equal(0, Run());
        File.Delete(Path.Combine(root, "src", "Extra", "Extra.csproj"));

        // Verify the inventory guard rejects the extra module before a dictionary lookup can fail.
        using var document = JsonDocument.Parse(report.ToJsonString());
        var error = Assert.Throws<InvalidDataException>(() => Program.Verify(root, document.RootElement));
        Assert.Equal("Report modules do not match production projects.", error.Message);
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsDuplicateBranchesAndInvalidCounts()
    {
        Branches.Add(Branches[0]!.DeepClone());
        Assert.Equal(1, Run());
        Branches.RemoveAt(Branches.Count - 1);
        Lines["1"] = -1;
        Assert.Equal(1, Run());
        Lines["1"] = 1;
        Lines["0"] = 1;
        Assert.Equal(1, Run());
        Lines.AsObject().Remove("0");
        Branches[0]!["Hits"] = -1;
        Assert.Equal(1, Run());
        Branches[0]!["Hits"] = 1;
        Branches[0]!["Line"] = 0;
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsMalformedCliInput()
    {
        Assert.Equal(1, Program.Main([]));
        Assert.Equal(1, Program.Main([root, root]));
        Assert.Equal(1, Program.Main([root, Path.Combine(root, "missing.json")]));
        File.WriteAllText(reportPath, report.ToJsonString());
        Assert.Equal(1, Program.Main(["\0", reportPath]));
        File.WriteAllText(reportPath, "{");
        Assert.Equal(1, Program.Main([root, reportPath]));
        File.WriteAllText(reportPath, "{\"duplicate\":{},\"duplicate\":{}}");
        Assert.Equal(1, Program.Main([root, reportPath]));
        File.WriteAllText(reportPath, "[]");
        Assert.Equal(1, Program.Main([root, reportPath]));
    }

    [Fact]
    public void RejectsProjectWithoutSourceDocuments()
    {
        Assert.Equal(0, Run());
        File.Delete(Path.Combine(root, "src", "Sample", "Example.cs"));
        report["Sample.dll"] = new JsonObject();
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsEmptyProjectInventoryEvenWhenReportMatches()
    {
        Assert.Equal(0, Run());
        Directory.Delete(Path.Combine(root, "src", "Sample"), true);
        report.Clear();
        using var document = JsonDocument.Parse(report.ToJsonString());
        var error = Assert.Throws<InvalidDataException>(() => Program.Verify(root, document.RootElement));
        Assert.Equal("No production projects found under src.", error.Message);
        Assert.Equal(1, Run());
    }

    [Fact]
    public void RejectsOtherInvalidReportTypes()
    {
        Lines["nonnumeric"] = 1;
        Assert.Equal(1, Run());
        Lines.AsObject().Remove("nonnumeric");
        Lines["99999999999999999999999"] = 1;
        Assert.Equal(1, Run());
        Lines.AsObject().Remove("99999999999999999999999");
        Method.AsObject().Remove(nameof(Lines));
        Assert.Equal(1, Run());
    }
}
