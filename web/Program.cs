using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Wzc.Foundation;

namespace Wzc.Web;

public static class ArchiveHost
{
    public static Task Main(string[] args)
    {
        if (!OperatingSystem.IsBrowser())
        {
            throw new PlatformNotSupportedException("The public archive requires a browser WebAssembly host.");
        }

        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        Configure(builder.Services, builder.RootComponents);
        return builder.Build().RunAsync();
    }

    public static void Configure(IServiceCollection services, RootComponentMappingCollection roots)
    {
        roots.Add<Catalogue>("#catalogue");
        using var stream = typeof(Catalogue).Assembly.GetManifestResourceStream("public.json")!;
        services.AddSingleton(ReadSnapshot(stream));
    }

    public static CongressIndex.Entry[] ReadSnapshot(Stream stream)
    {
        var entries = CongressIndex.ValidateSnapshot(JsonSerializer.Deserialize(stream, PublicData.Default.EntryArray));
        var routes = Enumerable.Range(1, 13).ToHashSet();
        foreach (var entry in entries)
        {
            if (!routes.Remove(entry.Edition))
            {
                throw new JsonException("Unexpected congress edition in public navigation.");
            }

            var route = FormattableString.Invariant($"wzc-{entry.Edition:00}");
            if (entry.Id != route)
            {
                throw new JsonException("Congress ID does not match its public route.");
            }
        }

        if (routes.Count != 0)
        {
            throw new JsonException("Incomplete public navigation.");
        }

        var ordered = entries.OrderBy(entry => entry.Edition).ToArray();
        for (int index = 1; index < ordered.Length; index++)
        {
            if (ordered[index].Year <= ordered[index - 1].Year)
            {
                throw new JsonException("Chronology conflicts with congress navigation.");
            }
        }

        return ordered;
    }
}

[JsonSerializable(typeof(CongressIndex.Entry[]))]
internal sealed partial class PublicData : JsonSerializerContext;
