using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wzc.Foundation;

public static class CongressIndex
{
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
        Resource[] Resources, JsonElement[] Corrections);

    public sealed record Entry(string Id, int Edition, int Year, string City, IReadOnlyList<Source> Citations,
        IReadOnlyList<Link> Resources);

    public sealed record Link(string Id, string Kind, Source Citation);

    public static IReadOnlyList<Entry> Read(string json)
    {
        var data = JsonSerializer.Deserialize<Catalogue>(json, Options) ?? throw new JsonException("Missing catalogue.");
        if (data.Version != 1 || data.Locale != "en" || data.Corrections.Length != 0)
        {
            throw new JsonException("Unsupported catalogue version, locale or correction format.");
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

        int[] openingYears = [1960, 1964, 1978, 1985, 1990, 1996, 2000, 2005, 2009, 2013, 2018, 2022, 2026];
        foreach (var item in editions.Values)
        {
            if (item.Id != FormattableString.Invariant($"wzc-{item.Edition:00}") || item.Year != openingYears[item.Edition - 1])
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

        return editions.Values
            .Where(x => x.Publication == "published" && x.Confidence == "sourced")
            .Where(x => x.SourceIds.All(id => IsPublic(sources[id])))
            .OrderBy(x => x.Edition)
            .Select(x => new Entry(x.Id, x.Edition, x.Year, x.City,
                x.SourceIds.Order(StringComparer.Ordinal).Select(id => sources[id]).ToArray(),
                resources.Values.Where(y => y.CongressId == x.Id && y.Publication == "published" && IsPublic(sources[y.SourceId]))
                    .OrderBy(y => y.Id, StringComparer.Ordinal)
                    .Select(y => new Link(y.Id, y.Kind, sources[y.SourceId])).ToArray()))
            .ToArray();
    }

    private static bool IsPublic(Source source) =>
        source.Access == "public" && source.Rights == "link-only" && source.Url.IsAbsoluteUri &&
        source.Url.Scheme == Uri.UriSchemeHttps && source.Url.UserInfo.Length == 0 && source.LinkHealth == "page-found";
}
