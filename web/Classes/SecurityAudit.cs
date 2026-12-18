using System.Security.Claims;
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

        private static readonly object SignInFailedKey = new();

        /// <summary>
        /// Writes one audit record for the current request about <paramref name="user"/>, the
        /// principal the event is about (the new cookie's on sign-in, otherwise the request's).
        /// Its actor and any emulated login both come from it. <paramref name="detail"/> is the
        /// sign-in method or why access failed; every request-supplied value is sanitized here.
        /// </summary>
        public static void Log(HttpContext? context, string eventName, ClaimsPrincipal? user, string? detail = null) =>
            Write(context, eventName, AuditIdentity.Actor(user), AuditIdentity.EmulatedUser(user), detail);

        /// <summary>
        /// Records a failed sign-in. There is no principal yet, only the login the provider
        /// returned, if any, so no emulated login is recorded.
        /// </summary>
        public static void LogSignInFailed(HttpContext? context, string? attemptedLogin, string? detail)
        {
            if (context is not null)
            {
                context.Items[SignInFailedKey] = true;
            }
            Write(context, SignInFailed, attemptedLogin, null, detail);
        }

        private static void Write(HttpContext? context, string eventName, string? userName, string? emulatedUser, string? detail)
        {
            if (context is null)
            {
                return;
            }

            // Unit tests build controllers with no services; skip the record there.
            if (context.RequestServices?.GetService<ILoggerFactory>() is not { } loggerFactory)
            {
                return;
            }

            loggerFactory
                .CreateLogger(LoggerName)
                .LogInformation(
                    "{Event} {UserName} {EmulatedUser} {Detail} {Method} {Path} {ClientIp}",
                    eventName,
                    LogSanitizer.SanitizeString(userName),
                    LogSanitizer.SanitizeString(emulatedUser),
                    LogSanitizer.SanitizeString(detail),
                    LogSanitizer.SanitizeString(context.Request.Method),
                    LogSanitizer.SanitizeString((context.Request.PathBase + context.Request.Path).Value),
                    context.Connection.RemoteIpAddress?.ToString());
        }

        /// <summary>
        /// True once this request logged <see cref="SignInFailed"/>. A failed CAS login ends in a
        /// Forbid, and its access-denied redirect should not count as a second event.
        /// </summary>
        public static bool SignInFailedThisRequest(HttpContext context) => context.Items.ContainsKey(SignInFailedKey);
    }
}
