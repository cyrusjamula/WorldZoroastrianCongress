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
        return CongressIndex.ValidateSnapshot(JsonSerializer.Deserialize(stream, PublicData.Default.EntryArray));
    }
}

[JsonSerializable(typeof(CongressIndex.Entry[]))]
internal sealed partial class PublicData : JsonSerializerContext;
