using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Classes;

namespace Viper.test.Classes;

public class RequestLogMiddlewareTests
{
    [Fact]
    public async Task LogsUserIpPathStatus_ReadAfterTheRestOfThePipeline()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.PathBase = "/2";
        context.Request.Path = "/api/effort/terms";
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");
        context.Request.Headers.UserAgent = "Mozilla/5.0\r\nforged";

        var entry = await Run(context, ctx =>
        {
            // Authentication runs downstream, so the user only exists once next returns.
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "jdoe")], "test"));
            ctx.Response.StatusCode = 403;
            return Task.CompletedTask;
        });

        Assert.NotNull(entry);
        Assert.Equal("GET", entry["Method"]);
        Assert.Equal("/2/api/effort/terms", entry["Path"]);
        Assert.Equal(403, entry["StatusCode"]);
        Assert.Equal("jdoe", entry["UserName"]);
        Assert.Equal("203.0.113.9", entry["ClientIp"]);
        Assert.DoesNotContain("\n", (string?)entry["UserAgent"]);
    }

    [Fact]
    public async Task UnhandledException_LogsAs500AndRethrows()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/Effort";
        var logger = new CapturingLogger();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Run(context, _ => throw new InvalidOperationException(), logger));

        Assert.NotNull(logger.Entry);
        Assert.Equal(500, logger.Entry["StatusCode"]);
    }

    [Fact]
    public async Task ExceptionAfterResponseStarted_LogsTheCommittedStatus()
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature { StatusCode = 200 });
        context.Request.Path = "/api/effort/export";
        var logger = new CapturingLogger();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Run(context, _ => throw new InvalidOperationException(), logger));

        Assert.NotNull(logger.Entry);
        Assert.Equal(200, logger.Entry["StatusCode"]);
    }

    [Fact]
    public async Task StaticFileThatFailsMidTransfer_IsLogged()
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature { StatusCode = 200 });
        context.Request.Path = "/2/vue/assets/index-abc123.js";
        var logger = new CapturingLogger();

        await Assert.ThrowsAsync<IOException>(() => Run(context, ctx =>
        {
            MarkServed(ctx, "index-abc123.js");
            throw new IOException();
        }, logger));

        Assert.NotNull(logger.Entry);
        Assert.Equal(200, logger.Entry["StatusCode"]);
    }

    [Theory]
    [InlineData("/2", "/health")]
    [InlineData("/2", "/health/detail")]
    [InlineData("/2", "/api/sessionTimeout")]
    public async Task SkipsHealthProbesAndSessionPolls(string pathBase, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = pathBase;
        context.Request.Path = path;

        Assert.Null(await Run(context, _ => Task.CompletedTask));
    }

    [Theory]
    [InlineData("/health/detail", 401)]
    [InlineData("/health", 503)]
    [InlineData("/health/other", 200)]
    [InlineData("/api/sessionTimeout", 500)]
    public async Task LogsFailedDeniedOrUnmappedQuietRequests(string path, int status)
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = "/2";
        context.Request.Path = path;

        Assert.NotNull(await Run(context, ctx =>
        {
            ctx.Response.StatusCode = status;
            return Task.CompletedTask;
        }));
    }

    [Fact]
    public async Task SkipsAssetsAStaticFileHandlerServed()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/2/vue/assets/index-abc123.js";

        Assert.Null(await Run(context, ctx =>
        {
            MarkServed(ctx, "index-abc123.js");
            return Task.CompletedTask;
        }));
    }

    [Fact]
    public async Task StaticFileAbortedByTheClient_IsLogged()
    {
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var context = new DefaultHttpContext { RequestAborted = aborted.Token };
        context.Request.Path = "/2/vue/assets/index-abc123.js";

        Assert.NotNull(await Run(context, ctx =>
        {
            MarkServed(ctx, "index-abc123.js");
            return Task.CompletedTask;
        }));
    }

    [Theory]
    [InlineData(304, false)]
    [InlineData(412, true)]
    [InlineData(416, true)]
    [InlineData(500, true)]
    public async Task StaticAssetLoggedOnlyWhenItFailed(int status, bool logged)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/2/vue/assets/index-abc123.js";

        var entry = await Run(context, ctx =>
        {
            MarkServed(ctx, "index-abc123.js");
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "text/plain";
            return Task.CompletedTask;
        });

        Assert.Equal(logged, entry is not null);
    }

    [Fact]
    public async Task LogsDynamicResponseOnAPathWithAnExtension()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/sitemap.xml";

        Assert.NotNull(await Run(context, _ => Task.CompletedTask));
    }

    [Theory]
    [InlineData("/Effort")]
    [InlineData("/CMS/Content/policy.v2")]
    public async Task LogsSpaShellServedAsStaticFile(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        Assert.NotNull(await Run(context, ctx =>
        {
            ctx.Request.Path = "/2/vue/src/effort/index.html";
            ctx.Response.ContentType = "text/html";
            MarkServed(ctx, "index.html");
            return Task.CompletedTask;
        }));
    }

    [Fact]
    public async Task LogsCachedSpaShell_A304WithNoContentType()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/Effort";

        Assert.NotNull(await Run(context, ctx =>
        {
            MarkServed(ctx, "index.html");
            ctx.Response.StatusCode = StatusCodes.Status304NotModified;
            return Task.CompletedTask;
        }));
    }

    [Fact]
    public async Task Emulation_LogsTheRealUserAndTheEmulatedOne()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/Effort";

        var entry = await Run(context, ctx =>
        {
            // ClaimsTransformer swaps Name to the emulated login and keeps NameIdentifier.
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "student1"), new Claim(ClaimTypes.NameIdentifier, "admin1")], "test"));
            return Task.CompletedTask;
        });

        Assert.NotNull(entry);
        Assert.Equal("admin1", entry["UserName"]);
        Assert.Equal("student1", entry["EmulatedUser"]);
    }

    private static void MarkServed(HttpContext context, string fileName)
    {
        var file = Substitute.For<IFileInfo>();
        file.Name.Returns(fileName);
        RequestLogMiddleware.MarkStaticFile(new StaticFileResponseContext(context, file));
    }

    [Fact]
    public async Task OriginalPathIsLogged_NotTheRewrittenSpaShell()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/Effort/terms";

        var entry = await Run(context, ctx =>
        {
            ctx.Request.Path = "/2/vue/src/effort/index.html";
            return Task.CompletedTask;
        });

        Assert.NotNull(entry);
        Assert.Equal("/Effort/terms", entry["Path"]);
    }

    private static async Task<Dictionary<string, object?>?> Run(
        HttpContext context, RequestDelegate next, CapturingLogger? logger = null)
    {
        logger ??= new CapturingLogger();
        var factory = Substitute.For<ILoggerFactory>();
        factory.CreateLogger(RequestLogMiddleware.LoggerName).Returns(logger);

        await new RequestLogMiddleware(next, factory).InvokeAsync(context);
        return logger.Entry;
    }

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }

    private sealed class CapturingLogger : ILogger
    {
        public Dictionary<string, object?>? Entry { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entry = ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(kv => kv.Key, kv => kv.Value);
        }
    }
}
