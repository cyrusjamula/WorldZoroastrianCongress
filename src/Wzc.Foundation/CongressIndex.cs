using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wzc.Foundation;

public static class CongressIndex
{
    private static readonly int[] OpeningYears = [1960, 1964, 1978, 1985, 1990, 1996, 2000, 2005, 2009, 2013, 2018, 2022, 2026];
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
    };

    public sealed record Source(string Id, string Publisher, Uri Url, DateOnly CheckedOn, string Access, string Rights, string LinkHealth);

    public sealed record Congress(string Id, int Edition, int Year, string Precision, string City,
        string[] SourceIds, string Confidence, string Publication);

    public sealed record Resource(string Id, string CongressId, string Kind, string SourceId, string Publication);

    private sealed record Catalogue(int Version, string Locale, Source[] Sources, Congress[] Congresses,
        Resource[] Resources, Detail[] Details, Correction[] Corrections);

    private sealed record Detail(string Id, string Kind, string ParentId, string Text, string SourceId,
        string Evidence, string Publication);

    private sealed record Correction(string Id, string TargetId, DateOnly Date, string Note, string SourceId, string Publication);

    public sealed record Item(string Id, string Kind, string ParentId, string Text, string Evidence, Source Citation);

    public sealed record Revision(string Id, string TargetId, DateOnly Date, string Note, Source Citation);

    public sealed record Entry(string Id, int Edition, int Year, string City, IReadOnlyList<Source> Citations,
        IReadOnlyList<Link> Resources, IReadOnlyList<Item> Details, IReadOnlyList<Revision> Corrections);

    public sealed record Link(string Id, string Kind, Source Citation);

    public static IReadOnlyList<Entry> Read(string json) =>
        Observe(ArchiveOperation.Validation, () => ReadCatalogue(json));

    private sealed record Batch(Source[] Sources, Resource[] Resources, Detail[] Details, Correction[] Corrections);

    public static IReadOnlyList<Entry> PreviewImport(string baseline, string batch) =>
        Observe(ArchiveOperation.Validation, () => PreviewBatch(baseline, batch));

    private static Entry[] PreviewBatch(string baseline, string batch)
    {
        var existing = JsonSerializer.Deserialize<Catalogue>(baseline, Options) ?? throw new JsonException("Missing baseline.");
        var incoming = JsonSerializer.Deserialize<Batch>(batch, Options) ?? throw new JsonException("Missing batch.");
        var merged = existing with
        {
            Sources = [.. existing.Sources, .. incoming.Sources],
            Resources = [.. existing.Resources, .. incoming.Resources],
            Details = [.. existing.Details, .. incoming.Details],
            Corrections = [.. existing.Corrections, .. incoming.Corrections],
        };

        var preview = ReadCatalogue(JsonSerializer.Serialize(merged, Options));
        if (incoming.Sources.Any(source => !IsPublic(source)))
        {
            throw new JsonException("Import requires public, checked link-only sources.");
        }

        var urls = existing.Sources.Where(source => source.Url.IsAbsoluteUri)
            .Select(source => source.Url.AbsoluteUri).ToHashSet(StringComparer.Ordinal);
        var resources = existing.Resources.Select(row => (row.CongressId, row.Kind, row.SourceId)).ToHashSet();
        if (incoming.Sources.Any(source => !urls.Add(source.Url.AbsoluteUri)) ||
            incoming.Resources.Any(row => !resources.Add((row.CongressId, row.Kind, row.SourceId))))
        {
            throw new JsonException("Duplicate source URL or congress resource.");
        }

        var visible = preview.SelectMany(entry => entry.Resources.Select(row => row.Id)
            .Concat(entry.Details.Select(row => row.Id))
            .Concat(entry.Corrections.Select(row => row.Id))).ToHashSet(StringComparer.Ordinal);
        var additions = incoming.Resources.Select(row => row.Id)
            .Concat(incoming.Details.Select(row => row.Id))
            .Concat(incoming.Corrections.Select(row => row.Id));
        if (!visible.IsSupersetOf(additions))
        {
            throw new JsonException("Import contains unpublished records or ineligible citations.");
        }

        return preview;
    }

    private static Entry[] ReadCatalogue(string json)
    {
        var data = JsonSerializer.Deserialize<Catalogue>(json, Options) ?? throw new JsonException("Missing catalogue.");
        if (data.Version != 1 || data.Locale != "en")
        {
            throw new JsonException("Unsupported catalogue version, locale.");
        }

        if (data.Sources.Any(x => x is null || string.IsNullOrWhiteSpace(x.Id) || string.IsNullOrWhiteSpace(x.Publisher)) ||
            data.Congresses.Any(x => x is null || string.IsNullOrWhiteSpace(x.Id)) ||
            data.Resources.Any(x => x is null || string.IsNullOrWhiteSpace(x.Id)))
        {
            throw new JsonException("Records require nonblank IDs and sources require a publisher.");
        }

        var sources = data.Sources.ToDictionary(x => x.Id, StringComparer.Ordinal);
        var editions = data.Congresses.ToDictionary(x => x.Id, StringComparer.Ordinal);
        var resources = data.Resources.ToDictionary(x => x.Id, StringComparer.Ordinal);
        var numbers = new HashSet<int>();
        foreach (var item in editions.Values)
        {
            if (!numbers.Add(item.Edition) || item.Edition < 1 || item.Year < 1 || item.Precision != "year" ||
                string.IsNullOrWhiteSpace(item.City) || item.SourceIds.Length == 0)
            {
                throw new JsonException("Invalid congress metadata.");
            }

            if (item.SourceIds.Distinct(StringComparer.Ordinal).Count() != item.SourceIds.Length)
            {
                throw new JsonException("Repeated citation.");
            }

            foreach (string id in item.SourceIds)
            {
                if (string.IsNullOrWhiteSpace(id) || !sources.ContainsKey(id))
                {
                    throw new JsonException("Unknown citation.");
                }
            }
        }

        if (!numbers.SetEquals(Enumerable.Range(1, 13)))
        {
            throw new JsonException("Version 1 requires editions 1 through 13.");
        }

        foreach (var item in editions.Values)
        {
            if (item.Id != FormattableString.Invariant($"wzc-{item.Edition:00}") || item.Year != OpeningYears[item.Edition - 1])
            {
                throw new JsonException("Edition identifier or opening year conflicts with the v1 chronology.");
            }
        }

        foreach (var link in resources.Values)
        {
            if (string.IsNullOrWhiteSpace(link.Kind))
            {
                throw new JsonException("Missing resource type.");
            }

            if (!editions.ContainsKey(link.CongressId) || !sources.ContainsKey(link.SourceId))
            {
                throw new JsonException("Unknown resource reference.");
            }
        }

        Validate(data);
        return editions.Values
            .Where(x => x.Publication == "published" && x.Confidence == "sourced")
            .Where(x => x.SourceIds.All(id => IsPublic(sources[id])))
            .OrderBy(x => x.Edition)
            .Select(Project)
            .ToArray();

        Entry Project(Congress congress)
        {
            var visible = new HashSet<string>(StringComparer.Ordinal) { congress.Id };
            var links = resources.Values
                .Where(y => y.CongressId == congress.Id && y.Publication == "published" && IsPublic(sources[y.SourceId]))
                .OrderBy(y => y.Id, StringComparer.Ordinal)
                .Select(y => new Link(y.Id, y.Kind, sources[y.SourceId])).ToArray();
            visible.UnionWith(links.Select(link => link.Id));
            var items = new List<Item>();
            foreach (var row in data.Details.OrderBy(d => Depth[d.Kind]).ThenBy(d => d.Id, StringComparer.Ordinal))
            {
                if (visible.Contains(row.ParentId) && row.Publication == "published" &&
                    row.Evidence != "unverified" && IsPublic(sources[row.SourceId]))
                {
                    items.Add(new Item(row.Id, row.Kind, row.ParentId, row.Text, row.Evidence, sources[row.SourceId]));
                    visible.Add(row.Id);
                }
            }

            var revisions = data.Corrections
                .Where(c => visible.Contains(c.TargetId) && c.Publication == "published" && IsPublic(sources[c.SourceId]))
                .OrderBy(c => c.Date).ThenBy(c => c.Id, StringComparer.Ordinal)
                .Select(c => new Revision(c.Id, c.TargetId, c.Date, c.Note, sources[c.SourceId])).ToArray();
            return new Entry(congress.Id, congress.Edition, congress.Year, congress.City,
                congress.SourceIds.Order(StringComparer.Ordinal).Select(id => sources[id]).ToArray(),
                links, items, revisions);
        }
    }

    private static readonly Dictionary<string, int> Depth = new(StringComparer.Ordinal)
    {
        ["session"] = 1,
        ["organization"] = 1,
        ["resolution"] = 1,
        ["speaker"] = 2,
        ["topic"] = 2,
        ["question"] = 2,
        ["answer"] = 3,
        ["claim"] = 4,
    };

    public static IEnumerable<Entry> Search(IEnumerable<Entry> entries, string term, string kind = "")
    {
        var query = term.Trim();
        return Observe(ArchiveOperation.Retrieval, () => entries.Where(entry =>
            (kind.Length == 0 || entry.Resources.Any(resource => resource.Kind == kind) ||
                entry.Details.Any(item => item.Kind == kind)) &&
            (entry.City.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                entry.Year.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(query, StringComparison.Ordinal) ||
                entry.Resources.Any(resource => resource.Kind.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                entry.Details.Any(item => item.Text.Contains(query, StringComparison.OrdinalIgnoreCase)))).ToArray());
    }

    private static T Observe<T>(ArchiveOperation operation, Func<T> execute)
    {
        using var activity = ArchiveTelemetry.Start(operation);
        var succeeded = false;
        try
        {
            var result = execute();
            succeeded = true;
            return result;
        }
        finally
        {
            ArchiveTelemetry.RecordOutcome(operation, succeeded);
        }
    }

    private static void Validate(Catalogue data)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var kinds = new Dictionary<string, string>(StringComparer.Ordinal);
        var citations = data.Sources.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        void Register(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
            {
                throw new JsonException("Blank or conflicting identifier.");
            }
        }

        foreach (var source in data.Sources)
        {
            Register(source.Id);
            if (source.CheckedOn == default)
            {
                throw new JsonException("Missing source verification date.");
            }
        }

        foreach (var congress in data.Congresses)
        {
            Register(congress.Id);
            kinds.Add(congress.Id, "congress");
        }

        foreach (var resource in data.Resources)
        {
            Register(resource.Id);
            kinds.Add(resource.Id, "resource");
        }

        foreach (var row in data.Details)
        {
            if (row is null || !Depth.ContainsKey(row.Kind) || string.IsNullOrWhiteSpace(row.Text) ||
                !citations.Contains(row.SourceId) || row.Evidence is not ("fact" or "editorial" or "unverified"))
            {
                throw new JsonException("Malformed archive detail.");
            }

            Register(row.Id);
            kinds.Add(row.Id, row.Kind);
        }

        foreach (var row in data.Details)
        {
            string? parent = kinds.GetValueOrDefault(row.ParentId);
            if (!ValidParent(row.Kind, parent))
            {
                throw new JsonException("Invalid detail relationship.");
            }
        }

        foreach (var change in data.Corrections)
        {
            if (change is null || !kinds.ContainsKey(change.TargetId) || change.Date == default ||
                string.IsNullOrWhiteSpace(change.Note) || !citations.Contains(change.SourceId))
            {
                throw new JsonException("Invalid correction.");
            }

            Register(change.Id);
        }
    }

    private static bool ValidParent(string kind, string? parent) => kind switch
    {
        "speaker" or "question" => parent == "session",
        "topic" => parent is "session" or "congress",
        "answer" => parent == "question",
        "claim" => parent is not (null or "claim"),
        _ => parent == "congress",
    };

    private static void RequireRecords<T>(IReadOnlyList<T>? records) where T : class
    {
        if (records is null || records.Any(record => record is null))
        {
            throw new JsonException("Missing snapshot collection or record.");
        }
    }

    public static Entry[] ValidateSnapshot(Entry[]? entries)
    {
        if (entries is null || entries.Length == 0)
        {
            throw new JsonException("Missing public catalogue.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var attribution = new Dictionary<string, Source>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id))
            {
                throw new JsonException("Missing or duplicate congress.");
            }

            if (string.IsNullOrWhiteSpace(entry.City))
            {
                throw new JsonException("Congress without a host city.");
            }

            RequireRecords(entry.Citations);
            RequireRecords(entry.Resources);
            RequireRecords(entry.Details);
            RequireRecords(entry.Corrections);
            if (entry.Citations.Count == 0)
            {
                throw new JsonException("Congress without public attribution.");
            }

            static bool UnsafeSegment(string value) => string.IsNullOrEmpty(value) ||
                value.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c != '-');

            if (entry.Resources.Any(resource => UnsafeSegment(resource.Kind)))
            {
                throw new JsonException("Invalid resource kind.");
            }

            var kinds = new Dictionary<string, string>(StringComparer.Ordinal) { [entry.Id] = "congress" };
            foreach (var id in entry.Resources.Select(link => link.Id).Concat(entry.Details.Select(item => item.Id))
                .Concat(entry.Corrections.Select(change => change.Id)))
            {
                if (UnsafeSegment(id) || !ids.Add(id))
                {
                    throw new JsonException("Invalid snapshot identifier.");
                }
            }

            foreach (var resource in entry.Resources)
            {
                kinds.Add(resource.Id, "resource");
            }

            foreach (var item in entry.Details)
            {
                kinds.Add(item.Id, item.Kind);
            }

            if (entry.Details.Any(item => item.Kind is null || item.ParentId is null ||
                !Depth.ContainsKey(item.Kind) || !ValidParent(item.Kind, kinds.GetValueOrDefault(item.ParentId))) ||
                entry.Corrections.Any(change => change.TargetId is null || !kinds.ContainsKey(change.TargetId)))
            {
                throw new JsonException("Invalid snapshot relationship.");
            }

            var citations = entry.Citations.Concat(entry.Resources.Select(row => row.Citation))
                .Concat(entry.Details.Select(row => row.Citation))
                .Concat(entry.Corrections.Select(row => row.Citation));
            foreach (var source in citations)
            {
                if (source?.Url is null || !IsPublic(source) || string.IsNullOrWhiteSpace(source.Id) ||
                    string.IsNullOrWhiteSpace(source.Publisher) || source.CheckedOn == default)
                {
                    throw new JsonException("Incomplete or ineligible public attribution.");
                }

                if (attribution.TryGetValue(source.Id, out var previous) &&
                    (previous != source || previous.Url.AbsoluteUri != source.Url.AbsoluteUri))
                {
                    throw new JsonException("Conflicting public attribution.");
                }

                attribution[source.Id] = source;
            }

            if (entry.Citations.DistinctBy(source => source.Id).Count() != entry.Citations.Count ||
                entry.Details.Any(item => string.IsNullOrWhiteSpace(item.Text) || item.Evidence is not ("fact" or "editorial")) ||
                entry.Corrections.Any(change => change.Date == default || string.IsNullOrWhiteSpace(change.Note)))
            {
                throw new JsonException("Ineligible public snapshot.");
            }
        }

        if (ids.Overlaps(attribution.Keys))
        {
            throw new JsonException("Source and record identifiers overlap.");
        }

        var routes = new HashSet<int>();
        foreach (var entry in entries)
        {
            if (entry.Edition is < 1 or > 13)
            {
                throw new JsonException("Edition outside the v1 archive.");
            }

            if (!routes.Add(entry.Edition))
            {
                throw new JsonException("Unexpected congress edition in public navigation.");
            }

            var route = FormattableString.Invariant($"wzc-{entry.Edition:00}");
            if (entry.Id != route || entry.Year != OpeningYears[entry.Edition - 1])
            {
                throw new JsonException("Congress ID does not match its public route.");
            }
        }

        return entries.OrderBy(entry => entry.Edition).ToArray();
    }

    private static bool IsPublic(Source source) =>
        source.Access == "public" && source.Rights == "link-only" && source.Url.IsAbsoluteUri &&
        source.Url.Scheme == Uri.UriSchemeHttps && source.Url.UserInfo.Length == 0 && source.LinkHealth == "page-found";
}
