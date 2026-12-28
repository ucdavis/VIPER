using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;
using NLog;
using Viper.Classes;

namespace Viper
{
    /// <summary>
	/// HTTP Helper class (static) that provides access to a number of system-wide objects and JSON errors
	/// </summary>
	public static class HttpHelper
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();
        private static IHttpContextAccessor? httpContextAccessor;
        private static IAuthorizationService? authorizationService;
        private static IDataProtectionProvider? dataProtectionProvider;
        private static IPublicUrlService? publicUrlService;

        /// <summary>
        /// Configures the helper with system-wide services (memory cache, configuration, environment, context accessor, authorization, data protection, public URL)
        /// </summary>
        public static void Configure(IMemoryCache? memoryCache, IConfiguration? configurationSettings, IWebHostEnvironment env, IHttpContextAccessor? contextAccessor, IAuthorizationService? authService, IDataProtectionProvider? dataProtection, IPublicUrlService? publicUrl)
        {
            Cache = memoryCache;
            Settings = configurationSettings;
            Environment = env;
            httpContextAccessor = contextAccessor;
            authorizationService = authService;
            dataProtectionProvider = dataProtection;
            publicUrlService = publicUrl;
        }

        /// <summary>
        /// Get any appsettings.json settings
        /// </summary>
        public static IConfiguration? Settings { get; private set; }

        /// <summary>
        /// The current enviroment (Development, Staging, Production)
        /// </summary>
        public static IWebHostEnvironment? Environment { get; private set; }

        /// <summary>
        /// Get the current HttpContext
        /// </summary>
        public static HttpContext? HttpContext
        {
            get
            {
                if (httpContextAccessor != null)
                {
                    return httpContextAccessor.HttpContext;
                }

                return null;
            }
        }

        /// <summary>
        /// Get the current memory cache
        /// </summary>
        public static IMemoryCache? Cache { get; private set; }

        /// <summary>
        /// Get the current logger
        /// </summary>
        public static Logger Logger { get { return logger; } }

        /// <summary>
        /// Get the authorization service
        /// </summary>
        public static IAuthorizationService? AuthorizationService { get { return authorizationService; } }

        /// <summary>
        /// Get the data protection service
        /// </summary>
        public static IDataProtectionProvider? DataProtectionProvider { get { return dataProtectionProvider; } }

        /// <summary>
        /// Gets the root URL including protocol and port for Viper.Net. Deployed environments
        /// return the configured canonical origin (Application:PublicBaseUrl); Development
        /// derives it from the request. See <see cref="IPublicUrlService"/>.
        /// </summary>
        public static string GetRootURL()
        {
            return publicUrlService?.BaseUrl ?? string.Empty;
        }
        /// <summary>
        /// Gets the root URL for ColdFusion Viper based off the enviroment
        /// </summary>
        public static string GetOldViperRootURL()
        {
            string oldViperURL = "https://viper.vetmed.ucdavis.edu";

            if (Environment?.EnvironmentName == "Development")
            {
                oldViperURL = "http://localhost";
            }
            else if (Environment?.EnvironmentName == "Test")
            {
                oldViperURL = "https://secure-test.vetmed.ucdavis.edu";
            }

            return oldViperURL;
        }

        /// <summary>
        /// Helper function to return a setting, including a null check for Settings
        /// </summary>
        /// <typeparam name="T">Type of setting to be returned, e.g. string</typeparam>
        /// <param name="section">Section for Settings.GetSection()</param>
        /// <param name="setting">Setting for section.GetValue&lt;T&gt;()</param>
        public static T? GetSetting<T>(string section, string setting)
        {
            return Settings == null
                ? default
                : Settings.GetSection(section).GetValue<T>(setting);
        }
    }
}
