using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Timeouts;
using ModelContextProtocol.AspNetCore;

namespace Wzc.Mcp;

public static class ArchiveServer
{
    private static readonly Meter Meter = new("Wzc.Mcp");
    private static readonly Counter<long> Responses = Meter.CreateCounter<long>("wzc.mcp.responses");

    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("wzc.mcp.duration", "s");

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
        app.Use(Measure);
        app.UseRequestTimeouts();
        app.Use(ValidateHeaders);
        app.UseRateLimiter();
        app.Use(Guard);
        app.MapGet("/health", () => Results.Ok(new { status = "ready" }));
        app.MapMcp("/api/mcp");
        return app;
    }

    internal static async Task Measure(HttpContext context, RequestDelegate next)
    {
        long start = Stopwatch.GetTimestamp();
        string outcome = "exception";
        try
        {
            await next(context);
            outcome = (context.Response.StatusCode / 100) switch
            {
                2 => "2xx",
                4 => "4xx",
                5 => "5xx",
                _ => "other",
            };
        }
        finally
        {
            var tag = new KeyValuePair<string, object?>("outcome", outcome);
            Responses.Add(1, tag);
            Duration.Record(Stopwatch.GetElapsedTime(start).TotalSeconds, tag);
        }
    }

    private static async Task ValidateHeaders(HttpContext context, RequestDelegate next)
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

        await next(context);
    }

    internal static async Task Guard(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (request.Path != "/health" && request.ContentLength is null)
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
        using var output = new LimitedOutput(original);
        response.Body = output;
        try
        {
            await next(context);
        }
        catch (ResponseLimitException) when (!response.HasStarted)
        {
            response.Clear();
            response.StatusCode = StatusCodes.Status502BadGateway;
        }
        finally
        {
            response.Body = original;
        }
    }
}

internal sealed class ResponseLimitException : IOException;

internal sealed class LimitedOutput(Stream target) : Stream
{
    private int written;

    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => written;
    public override long Position { get => written; set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Flush() => target.Flush();
    public override Task FlushAsync(CancellationToken cancellationToken) => target.FlushAsync(cancellationToken);

    public override void Write(byte[] buffer, int offset, int count)
    {
        Reserve(count);
        target.Write(buffer, offset, count);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        Reserve(buffer.Length);
        return target.WriteAsync(buffer, cancellationToken);
    }

    private void Reserve(int count)
    {
        if ((uint)count > 65536 - written)
        {
            throw new ResponseLimitException();
        }

        written += count;
    }
}
