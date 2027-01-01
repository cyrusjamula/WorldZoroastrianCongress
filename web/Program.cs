using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Wzc.Foundation;
using Wzc.Web;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Catalogue>("#catalogue");
using var stream = typeof(Catalogue).Assembly.GetManifestResourceStream("public.json")!;
builder.Services.AddSingleton(JsonSerializer.Deserialize(stream, PublicData.Default.EntryArray)!);
await builder.Build().RunAsync();

[JsonSerializable(typeof(CongressIndex.Entry[]))]
internal sealed partial class PublicData : JsonSerializerContext;
