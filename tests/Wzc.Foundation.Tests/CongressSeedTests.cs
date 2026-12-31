using System.Text.Json;
using Xunit;

namespace Wzc.Foundation.Tests;

public sealed class CongressSeedTests
{
    [Fact]
    public void SeedHasStableEditionsAndResolvablePublicReferences()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "congresses.v1.json")));
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal("en", root.GetProperty("locale").GetString());
        var sources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in root.GetProperty("sources").EnumerateArray())
        {
            Assert.True(sources.Add(Id(source)));
            Assert.False(string.IsNullOrWhiteSpace(source.GetProperty("publisher").GetString()));
            var link = new Uri(source.GetProperty("url").GetString()!, UriKind.Absolute);
            Assert.Equal(Uri.UriSchemeHttps, link.Scheme);
            Assert.Empty(link.UserInfo);
            Assert.Equal("public", source.GetProperty("access").GetString());
            Assert.Equal("link-only", source.GetProperty("rights").GetString());
            Assert.True(DateOnly.TryParseExact(source.GetProperty("checkedOn").GetString(), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _));
        }

        int[] years = [1960, 1964, 1978, 1985, 1990, 1996, 2000, 2005, 2009, 2013, 2018, 2022, 2026];
        var editions = root.GetProperty("congresses");
        Assert.Equal(years.Length, editions.GetArrayLength());
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < years.Length; i++)
        {
            var item = editions[i];
            Assert.Equal(FormattableString.Invariant($"wzc-{i + 1:00}"), Id(item));
            Assert.True(ids.Add(Id(item)));
            Assert.Equal(i + 1, item.GetProperty("edition").GetInt32());
            Assert.Equal(years[i], item.GetProperty("year").GetInt32());
            Assert.Equal("year", item.GetProperty("precision").GetString());
            Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("city").GetString()));
            Assert.Equal("published", item.GetProperty("publication").GetString());
            var citations = item.GetProperty("sourceIds").EnumerateArray().ToArray();
            Assert.NotEmpty(citations);
            Assert.All(citations, citation => Assert.Contains(citation.GetString()!, sources));
        }

        var resources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var resource in root.GetProperty("resources").EnumerateArray())
        {
            Assert.True(resources.Add(Id(resource)));
            Assert.Contains(resource.GetProperty("congressId").GetString()!, ids);
            Assert.Contains(resource.GetProperty("sourceId").GetString()!, sources);
            Assert.Equal("published", resource.GetProperty("publication").GetString());
        }

        Assert.NotEmpty(resources);
    }

    private static string Id(JsonElement item)
    {
        string? value = item.GetProperty("id").GetString();
        Assert.False(string.IsNullOrWhiteSpace(value));
        return value;
    }
}
