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
        var entries = JsonSerializer.Deserialize(stream, PublicData.Default.EntryArray);
        if (entries is null || entries.Length == 0)
        {
            throw new JsonException("Missing public catalogue.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (entry is null || !ids.Add(entry.Id))
            {
                throw new JsonException("Missing or duplicate congress.");
            }

            if (string.IsNullOrWhiteSpace(entry.City))
            {
                throw new JsonException("Congress without a host city.");
            }

            if (entry.Citations.Count == 0)
            {
                throw new JsonException("Congress without public attribution.");
            }

            foreach (var source in entry.Citations)
            {
                if (!source.Url.IsAbsoluteUri || source.Url.UserInfo.Length != 0)
                {
                    throw new JsonException("Invalid attribution URL.");
                }

                if (source.Access != "public" || source.Url.Scheme != Uri.UriSchemeHttps)
                {
                    throw new JsonException("Invalid public source.");
                }
            }
        }

        return entries;
    }
}

[JsonSerializable(typeof(CongressIndex.Entry[]))]
internal sealed partial class PublicData : JsonSerializerContext;
