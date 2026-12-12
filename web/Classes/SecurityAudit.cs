using Viper.Classes.Utilities;

namespace Viper.Classes
{
    /// <summary>
    /// The security audit trail: sign-ins, failed sign-ins, sign-outs and access denied, one JSON
    /// line each. nlog.config writes it to the Audit folder at Info in every environment, because
    /// TEST and PROD log everything else only from Warning up.
    /// </summary>
    public static class SecurityAudit
    {
        /// <summary>The logger name the nlog.config rule matches; keep the two in step.</summary>
        public const string LoggerName = "SecurityAudit";

        public const string SignIn = "SignIn";
        public const string SignInFailed = "SignInFailed";
        public const string SignOut = "SignOut";
        public const string SessionRevoked = "SessionRevoked";
        /// <summary>A browser presented a cookie for a session already revoked by <see cref="SessionRevoked"/>.</summary>
        public const string RevokedSessionRejected = "RevokedSessionRejected";
        public const string AccessDenied = "AccessDenied";

        /// <summary>
        /// Writes one audit record for the current request. <paramref name="detail"/> is the
        /// sign-in method or why a sign-in failed; every request-supplied value is sanitized here.
        /// </summary>
        public static void Log(HttpContext? context, string eventName, string? userName, string? detail = null)
        {
            // Unit tests build controllers with no HttpContext, or one with no services; skip the record there.
            if (context is null || context.RequestServices?.GetService<ILoggerFactory>() is not { } loggerFactory)
            {
                return;
            }

            loggerFactory
                .CreateLogger(LoggerName)
                .LogInformation(
                    "{Event} {UserName} {Detail} {Method} {Path} {ClientIp}",
                    eventName,
                    LogSanitizer.SanitizeString(userName),
                    LogSanitizer.SanitizeString(detail),
                    LogSanitizer.SanitizeString(context.Request.Method),
                    LogSanitizer.SanitizeString((context.Request.PathBase + context.Request.Path).Value),
                    context.Connection.RemoteIpAddress?.ToString());
        }
    }
}
