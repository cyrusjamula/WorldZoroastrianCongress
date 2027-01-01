using System.Globalization;
using System.Text.Json;

namespace Wzc.CoverageGate;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: Wzc.CoverageGate <repository-root> <coverlet-report.json>");
            return 1;
        }

        try
        {
            using var report = JsonDocument.Parse(File.ReadAllText(args[1]));
            return Verify(Path.GetFullPath(args[0]), report.RootElement) ? 0 : 1;
        }
        catch (InvalidDataException error)
        {
            Console.Error.WriteLine($"Coverage rejected: {error.Message}");
            return 1;
        }
        catch (Exception error) when (error is IOException or JsonException or InvalidOperationException or ArgumentException or FormatException or OverflowException or KeyNotFoundException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Coverage rejected: {error.GetType().Name}");
            return 1;
        }
    }

    private static readonly string[] ProductionRoots = ["src", "web"];

    public static bool Verify(string root, JsonElement report)
    {
        var projects = ProductionRoots
            .Select(folder => Path.Combine(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories))
            .ToDictionary(project => Path.GetFileNameWithoutExtension(project) + ".dll",
                project => Directory.EnumerateFiles(Path.GetDirectoryName(project)!, "*", SearchOption.AllDirectories)
                    .Where(path => Path.GetExtension(path) is ".cs" or ".razor")
                    .Where(path => !Path.GetRelativePath(Path.GetDirectoryName(project)!, path)
                        .Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                    .ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        var modules = Object(report);
        Require(projects.Count > 0, "No production projects found under src.");
        Require(projects.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(modules.Keys), "Report modules do not match production projects.");

        var passed = true;
        var totals = new Counts();
        foreach (var module in modules)
        {
            var documents = Object(module.Value);
            var expected = projects[module.Key];
            var actual = documents.Keys.ToDictionary(path => Path.GetFullPath(path, root), path => path, StringComparer.Ordinal);
            Require(expected.Count > 0, "A production project has no C# source files.");
            Require(expected.SetEquals(actual.Keys), "Report documents do not match project source files.");

            var counts = new Counts();
            foreach (var file in documents.Values)
            {
                counts += Measure(file);
            }

            Require(counts.Branches > 0, "A module has no measured branches.");
            passed &= Report(module.Key, counts);
            totals += counts;
        }

        return Report("aggregate", totals) & passed;
    }

    private static Dictionary<string, JsonElement> Object(JsonElement element) =>
        element.EnumerateObject().ToDictionary(property => property.Name, property => property.Value, StringComparer.Ordinal);

    private static Counts Measure(JsonElement file)
    {
        var lines = new Dictionary<int, int>();
        var branches = new Dictionary<(string Class, string Method, int Line, int Offset, int EndOffset, int Path, int Ordinal), int>();
        foreach (var type in Object(file))
        {
            foreach (var method in Object(type.Value))
            {
                foreach (var line in Object(method.Value.GetProperty("Lines")))
                {
                    int number = int.Parse(line.Key, NumberStyles.None, CultureInfo.InvariantCulture);
                    int hits = line.Value.GetInt32();
                    Require(number > 0, "A source line number is not positive.");
                    Require(hits >= 0, "A line hit count is negative.");
                    lines[number] = Math.Max(lines.GetValueOrDefault(number), hits);
                }

                foreach (var branch in method.Value.GetProperty("Branches").EnumerateArray())
                {
                    var fields = Object(branch);
                    int Field(string name)
                    {
                        int value = fields[name].GetInt32();
                        Require(value >= 0, "A branch field is negative.");
                        return value;
                    }

                    int number = Field("Line");
                    Require(number > 0, "A branch line number is not positive.");
                    var key = (type.Key, method.Key, number, Field("Offset"), Field("EndOffset"), Field("Path"), Field("Ordinal"));
                    Require(branches.TryAdd(key, Field("Hits")), "Duplicate branch identity in a source document.");
                }
            }
        }

        Require(lines.Count > 0, "A source document has no measured lines.");
        return new Counts(lines.Values.Count(hits => hits > 0), lines.Count,
            branches.Values.Count(hits => hits > 0), branches.Count);
    }

    private static bool Report(string name, Counts value)
    {
        Console.WriteLine(FormattableString.Invariant($"{name}: lines {value.CoveredLines}/{value.Lines} ({100.0 * value.CoveredLines / value.Lines:F2}%); branches {value.CoveredBranches}/{value.Branches} ({100.0 * value.CoveredBranches / value.Branches:F2}%)"));
        return (long)value.CoveredLines * 100 >= 95L * value.Lines &
            (long)value.CoveredBranches * 100 >= 95L * value.Branches;
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition)
        {
            throw new InvalidDataException(reason);
        }
    }

    private readonly record struct Counts(int CoveredLines, int Lines, int CoveredBranches, int Branches)
    {
        public static Counts operator +(Counts left, Counts right) => new(
            checked(left.CoveredLines + right.CoveredLines), checked(left.Lines + right.Lines),
            checked(left.CoveredBranches + right.CoveredBranches), checked(left.Branches + right.Branches));
    }
}
