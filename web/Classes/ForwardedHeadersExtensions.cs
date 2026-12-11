using Microsoft.AspNetCore.HttpOverrides;
using NLog;
using System.Net;
using Viper.Classes.Utilities;

namespace Viper.Classes
{
    /// <summary>
    /// Wires <see cref="ForwardedHeadersOptions"/> for the test/prod proxy
    /// chain (User -> Cloudflare -> F5 -> ARR -> app). Kept out of Program.cs
    /// so Main stays small.
    /// </summary>
    public static class ForwardedHeadersExtensions
    {
        // The F5's internal IP. Static so it's only parsed once per process.
        private static readonly IPAddress F5InternalIp = IPAddress.Parse("192.168.56.134");

        /// <summary>
        /// Registers ForwardedHeadersOptions with ARR, the F5 and the Cloudflare
        /// CIDRs as trusted proxies. No-op in Development (UseForwardedHeaders isn't
        /// applied there either, and we want to avoid the cloudflare.com fetch
        /// on every local startup).
        /// </summary>
        public static IServiceCollection AddViperForwardedHeaders(
            this IServiceCollection services,
            IHostEnvironment environment,
            Logger logger)
        {
            if (environment.IsDevelopment())
            {
                return services;
            }

            var cloudflareCidrs = CloudflareNetworks.FetchOrFallback(logger);
            services.Configure<ForwardedHeadersOptions>(options =>
                ConfigureOptions(options, cloudflareCidrs, logger));

            return services;
        }

        // Split from AddViperForwardedHeaders so tests can pass CIDRs without
        // the cloudflare.com fetch.
        internal static void ConfigureOptions(
            ForwardedHeadersOptions options,
            IEnumerable<string> cloudflareCidrs,
            Logger logger)
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Add(F5InternalIp);

            // ARR proxies each blue/green slot from the same server, over
            // IPv4 or IPv6 loopback. Both are trusted by default (the
            // middleware maps ::ffff:127.0.0.1 to IPv4 first); added here so
            // the hop is on record.
            options.KnownProxies.Add(IPAddress.Loopback);
            options.KnownProxies.Add(IPAddress.IPv6Loopback);

            // The chain is User -> Cloudflare -> F5 -> ARR -> app, so the
            // middleware must walk three proxy hops to land on the real client
            // IP. The walk stops at the first untrusted address, so a shorter
            // chain (no ARR in front) resolves the same client.
            options.ForwardLimit = 3;
            AddCloudflareCidrs(options, cloudflareCidrs, logger);
        }

        /// <summary>
        /// True when the request came straight from this server. Public
        /// traffic never does: ARR sends X-Forwarded-For, and
        /// UseForwardedHeaders has already replaced the address by the time
        /// this runs. What is left is the ARR health test and the deploy
        /// script probing a slot over plain HTTP on localhost.
        /// </summary>
        internal static bool IsLoopbackRequest(HttpContext context)
        {
            var address = context.Connection.RemoteIpAddress;
            if (address is null)
            {
                return false;
            }

            return IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);
        }

        // cidrs come from cloudflare.com (or our hardcoded fallback). A single
        // malformed entry in the live response shouldn't crash startup - skip
        // it and keep the rest of the allowlist.
        private static void AddCloudflareCidrs(
            ForwardedHeadersOptions options,
            IEnumerable<string> cidrs,
            Logger logger)
        {
            foreach (var cidr in cidrs)
            {
                try
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(cidr));
                }
                catch (FormatException ex)
                {
                    logger.Warn(ex, "Skipping invalid Cloudflare CIDR: {Cidr}", LogSanitizer.SanitizeString(cidr));
                }
            }
        }
    }
}
