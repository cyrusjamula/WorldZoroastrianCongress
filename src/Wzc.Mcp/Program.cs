using System.Diagnostics.Metrics;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Timeouts;
using ModelContextProtocol.AspNetCore;

namespace Wzc.Mcp;

public static class ArchiveServer
{
    private static readonly Meter Meter = new("Wzc.Mcp");
    private static readonly Counter<long> Responses = Meter.CreateCounter<long>("wzc.mcp.responses");

    public static async Task Main(string[] args)
    {
        await using var app = Build();
        if (args.Length != 0)
        {
            if (args.Length != 1 || args[0] != "--check")
            {
                throw new ArgumentException("Only --check is supported.", nameof(args));
            }

            return;
        }

        await app.RunAsync();
    }

    public static WebApplication Build(int port = 5188, int permits = 60)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(System.Net.IPAddress.Loopback, port);
            options.Limits.MaxRequestBodySize = 16384;
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(5);
        });
        var site = new Uri("http://127.0.0.1:4173/");
        builder.Services.AddMcpServer()
            .WithHttpTransport(o => o.SessionMode = HttpServerSessionMode.Stateless)
            .WithTools(new ArchiveTools(site));
        builder.Services.AddRequestTimeouts(o =>
            o.DefaultPolicy = new RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(10) });
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
                RateLimitPartition.GetFixedWindowLimiter("archive", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permits,
                    Window = TimeSpan.FromMinutes(1),
                }));
        });

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            await next(context);
            Responses.Add(1, new KeyValuePair<string, object?>("status", context.Response.StatusCode));
        });
        app.UseRateLimiter();
        app.UseRequestTimeouts();
        app.Use(Guard);
        app.MapGet("/health", () => Results.Ok(new { status = "ready" }));
        app.MapMcp("/api/mcp");
        return app;
    }

    internal static async Task Guard(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (request.Host.Host != "127.0.0.1" ||
            (request.Headers.TryGetValue("Origin", out var origin) && origin.ToString() != "http://127.0.0.1:4173"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (request.Path == "/health")
        {
            await next(context);
            return;
        }

        if (!HttpMethods.IsPost(request.Method))
        {
            context.Response.Headers.Allow = "POST";
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        if (!request.HasJsonContentType())
        {
            context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return;
        }

        if (request.ContentLength > 16384)
        {
            context.Response.Headers.Connection = "close";
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        if (request.ContentLength is null)
        {
            request.EnableBuffering();
            try
            {
                await request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
                request.Body.Position = 0;
            }
            catch (BadHttpRequestException exception) when (exception.StatusCode == 413)
            {
                context.Response.Headers.Connection = "close";
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                return;
            }
        }

        var response = context.Response;
        var original = response.Body;
        using var buffer = new MemoryStream();
        response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            response.Body = original;
        }

        if (buffer.Length > 65536)
        {
            response.Clear();
            response.StatusCode = StatusCodes.Status502BadGateway;
            return;
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(original, context.RequestAborted);
    }
}
