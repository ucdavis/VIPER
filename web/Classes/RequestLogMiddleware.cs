using System.Diagnostics;
using Viper.Classes.Utilities;

namespace Viper.Classes
{
    /// <summary>
    /// Writes one line per request (who, from where, what, outcome, how long) to the RequestLog
    /// logger, which nlog.config sends to its own JSON file so Elastic gets parsed fields.
    /// Sits outside the exception and status-code handlers so it sees the final status once.
    /// </summary>
    public class RequestLogMiddleware
    {
        /// <summary>The logger name the nlog.config rule matches; keep the two in step.</summary>
        public const string LoggerName = "RequestLog";

        private static readonly object StaticFileKey = new();

        private readonly RequestDelegate _next;
        private readonly ILogger _logger;

        public RequestLogMiddleware(RequestDelegate next, ILoggerFactory loggerFactory)
        {
            _next = next;
            _logger = loggerFactory.CreateLogger(LoggerName);
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Read up front: the SPA shell rewriter replaces Request.Path further down.
            var appPath = context.Request.Path;
            var path = context.Request.PathBase + appPath;
            var start = Stopwatch.GetTimestamp();
            var threw = false;

            try
            {
                await _next(context);
            }
            catch
            {
                // Nothing downstream handled it, so the server answers 500 unless headers already went out.
                threw = true;
                throw;
            }
            finally
            {
                var statusCode = threw && !context.Response.HasStarted
                    ? StatusCodes.Status500InternalServerError
                    : context.Response.StatusCode;
                // A transfer that failed mid-body keeps its 200, so the throw itself has to keep it in.
                if (threw || !IsNoise(context, appPath, statusCode))
                {
                    _logger.LogInformation(
                        "{Method} {Path} {StatusCode} {DurationMs}ms {UserName} {ClientIp} {UserAgent}",
                        LogSanitizer.SanitizeString(context.Request.Method),
                        LogSanitizer.SanitizeString(path.Value),
                        statusCode,
                        (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds,
                        context.User.Identity?.Name,
                        context.Connection.RemoteIpAddress?.ToString(),
                        LogSanitizer.SanitizeString(context.Request.Headers.UserAgent.ToString()));
                }
            }
        }

        /// <summary>
        /// Flags a request as a static asset so it is left out of the log. Call from each static
        /// file handler's OnPrepareResponse. Dev Vite-proxied assets are not marked, so they are logged.
        /// </summary>
        public static void MarkStaticFile(HttpContext context) => context.Items[StaticFileKey] = true;

        // Successful load balancer health probes (failed or denied ones stay logged), and static
        // assets a file handler served, which IIS already logs and would otherwise bury the page
        // and API requests. appPath is relative to PathBase, so "/health" matches under /2 too.
        private static bool IsNoise(HttpContext context, PathString appPath, int statusCode)
        {
            var succeeded = statusCode is >= 200 and < 300;
            if (succeeded && (appPath.Equals("/health", StringComparison.OrdinalIgnoreCase)
                || appPath.Equals("/health/detail", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            // The marker is set before the file is sent and also on 412/416, so only a success or
            // a cache hit counts. The SPA shell is HTML and is kept, whatever the route looks like.
            var servedAsset = context.Items.ContainsKey(StaticFileKey)
                && context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) != true;
            return servedAsset && (succeeded || statusCode == StatusCodes.Status304NotModified);
        }
    }

    public static class RequestLogMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequestLog(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<RequestLogMiddleware>();
        }
    }
}
