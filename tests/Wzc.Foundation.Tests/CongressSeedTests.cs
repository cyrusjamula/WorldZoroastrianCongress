using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Wzc.Foundation.Tests;

[TestClass]
public sealed class CongressSeedTests
{
    [TestMethod]
    public void SeedHasStableEditionsAndResolvablePublicReferences()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "congresses.v1.json")));
        var root = document.RootElement;
        Assert.AreEqual(1, root.GetProperty("version").GetInt32());
        Assert.AreEqual("en", root.GetProperty("locale").GetString());
        var sources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in root.GetProperty("sources").EnumerateArray())
        {
            Assert.IsTrue(sources.Add(Id(source)));
            Assert.IsFalse(string.IsNullOrWhiteSpace(source.GetProperty("publisher").GetString()));
            var link = new Uri(source.GetProperty("url").GetString()!, UriKind.Absolute);
            Assert.AreEqual(Uri.UriSchemeHttps, link.Scheme);
            Assert.IsEmpty(link.UserInfo);
            Assert.AreEqual("public", source.GetProperty("access").GetString());
            Assert.AreEqual("link-only", source.GetProperty("rights").GetString());
            Assert.IsTrue(DateOnly.TryParseExact(source.GetProperty("checkedOn").GetString(), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _));
        }

        int[] years = [1960, 1964, 1978, 1985, 1990, 1996, 2000, 2005, 2009, 2013, 2018, 2022, 2026];
        var editions = root.GetProperty("congresses");
        Assert.AreEqual(years.Length, editions.GetArrayLength());
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < years.Length; i++)
        {
            var item = editions[i];
            Assert.AreEqual(FormattableString.Invariant($"wzc-{i + 1:00}"), Id(item));
            Assert.IsTrue(ids.Add(Id(item)));
            Assert.AreEqual(i + 1, item.GetProperty("edition").GetInt32());
            Assert.AreEqual(years[i], item.GetProperty("year").GetInt32());
            Assert.AreEqual("year", item.GetProperty("precision").GetString());
            Assert.IsFalse(string.IsNullOrWhiteSpace(item.GetProperty("city").GetString()));
            Assert.AreEqual("published", item.GetProperty("publication").GetString());
            var citations = item.GetProperty("sourceIds").EnumerateArray().ToArray();
            Assert.IsNotEmpty(citations);
            foreach (var citation in citations)
            {
                Assert.Contains(citation.GetString()!, sources);
            }
        }

        var resources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var resource in root.GetProperty("resources").EnumerateArray())
        {
            Assert.IsTrue(resources.Add(Id(resource)));
            Assert.Contains(resource.GetProperty("congressId").GetString()!, ids);
            Assert.Contains(resource.GetProperty("sourceId").GetString()!, sources);
            Assert.AreEqual("published", resource.GetProperty("publication").GetString());
        }

        Assert.IsNotEmpty(resources);
    }

    private static string Id(JsonElement item)
    {
        string? value = item.GetProperty("id").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(value));
        return value;
    }
}
