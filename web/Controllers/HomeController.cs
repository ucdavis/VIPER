using System.Collections;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Polly.Timeout;
using Viper.Areas.CMS.Data;
using Viper.Classes;
using Viper.Classes.SQLContext;
using Viper.Classes.Utilities;
using Viper.Models;
using Viper.Models.AAUD;
using Web.Authorization;
using LogLevel = NLog.LogLevel;

namespace Viper.Controllers
{
    public class HomeController : AreaController
    {
        private readonly AAUDContext _aAUDContext;
        private readonly RAPSContext _rapsContext;
        private readonly VIPERContext _viperContext;
        // An XML namespace identifier, not a network endpoint. The scheme is part of the
        // literal CAS responses are namespaced with; changing it stops the elements matching.
#pragma warning disable S5332 // Using http protocol is insecure
        private readonly XNamespace _ns = "http://www.yale.edu/tp/cas";
#pragma warning restore S5332
        private readonly IHttpClientFactory _clientFactory;
        private readonly CasSettings _settings;
        private readonly IPublicUrlService _publicUrl;
        private readonly AuthenticationSettings _authSettings;
        private readonly List<string> _casAttributesToCapture = new() { "authenticationDate", "credentialType" };
        private readonly IUserHelper _userHelper;
        private readonly IActionDescriptorCollectionProvider _actionDescriptorProvider;

        public HomeController(IHttpClientFactory clientFactory, IOptions<CasSettings> settingsOptions, IPublicUrlService publicUrl, IOptions<AuthenticationSettings> authSettingsOptions, AAUDContext aAUDContext, RAPSContext rapsContext, VIPERContext viperContext, IActionDescriptorCollectionProvider actionDescriptorProvider)
        {
            this._clientFactory = clientFactory;
            this._settings = settingsOptions.Value;
            this._publicUrl = publicUrl;
            this._authSettings = authSettingsOptions.Value;
            this._aAUDContext = aAUDContext;
            this._rapsContext = rapsContext;
            this._viperContext = viperContext;
            this._userHelper = new UserHelper();
            this._actionDescriptorProvider = actionDescriptorProvider;
        }
        /// <summary>
        /// VIPER 2 home page
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        [SearchName(FriendlyName = "Viper 2 Homepage")]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                // Anonymous splash served in-place at "/". The authenticated home response
                // below keeps its default caching.
                return WelcomeSplash(returnUrl: null, destinationLabel: null);
            }
            return View();
        }

        /// <summary>
        /// Unauthenticated landing/splash page. Anonymous users see the welcome splash;
        /// authenticated users are redirected to the validated ReturnUrl or "/".
        /// </summary>
        [Route("/[action]")]
        [AllowAnonymous]
        [SearchExclude]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
#pragma warning disable S6967 // Action only reads ReturnUrl, no model binding required
        public IActionResult Welcome([FromQuery] string? ReturnUrl = null)
#pragma warning restore S6967
        {
            // Normalize "~/..." to "/..." (mirrors Login) so the loop-guard catches
            // ~/welcome and ~/login and we never emit a "~/" redirect target.
            ReturnUrl = NormalizeAppRelativeUrl(ReturnUrl);

            // In a subpath deployment the ReturnUrl carries the PathBase (e.g. "/2/ClinicalScheduler"),
            // so strip it once here — the classifier and label resolver both need it root-relative.
            // The full ReturnUrl is preserved for the redirect/links back.
            var relativeReturnUrl = StripPathBase(ReturnUrl, Request.PathBase.Value);

            if (!IsSafeReturnUrl(ReturnUrl))
            {
                ReturnUrl = null;
                relativeReturnUrl = null;
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                // "~/" (not "/") so the app root keeps the PathBase ("/2/") in a subpath deployment
                // instead of redirecting out to the domain root (the legacy site). A ReturnUrl outside
                // the PathBase would land there too, so it gets the same fallback as Login.
                return LocalRedirect(string.IsNullOrEmpty(ReturnUrl) || !IsUnderPathBase(ReturnUrl) ? "~/" : ReturnUrl);
            }

            // An /api ReturnUrl gets a 401 rather than a sign-in page. With one provider the
            // deep-link branch below enforces this by way of /login, but when both are offered that
            // branch is skipped, so the guard has to be stated here or the two modes disagree.
            if (relativeReturnUrl != null && IsApiPath(relativeReturnUrl))
            {
                return Unauthorized();
            }

            // Only passive arrivals get the splash: the bare site root or a top-level area
            // landing page (e.g. "/ClinicalScheduler"). A deep link (e.g. "/ClinicalScheduler/rotation")
            // skips the interstitial and goes straight to the provider so we don't interrupt a
            // targeted workflow.
            //
            // When both providers are offered there is nothing to skip to: the splash is the only
            // place the user can pick one, so every anonymous arrival gets it. This is also what
            // keeps /welcome and /login from bouncing off each other, since /login sends the
            // two-provider case back here.
            if (!_authSettings.HasProviderChoice
                && !IsSplashTarget(relativeReturnUrl, GetAreaNames(_actionDescriptorProvider)))
            {
                return RedirectToAction(nameof(Login), new { ReturnUrl });
            }

            return WelcomeSplash(ReturnUrl, WelcomePageHelper.ResolveDestinationLabel(relativeReturnUrl));
        }

        // Single owner of the splash's ViewData and cache-header contract, shared by /welcome and by
        // the anonymous "/" landing. Welcome carries [ResponseCache(NoStore, Location=None)]; Index
        // has no such attribute, so the headers are set here to keep the two responses identical.
        private IActionResult WelcomeSplash(string? returnUrl, string? destinationLabel)
        {
            Response.Headers["Cache-Control"] = "no-store,no-cache";
            Response.Headers["Pragma"] = "no-cache";

            ViewData["ReturnUrl"] = returnUrl;
            ViewData["Hero"] = PickRandomHeroKey();
            ViewData["DestinationLabel"] = destinationLabel;
            ViewData["CasEnabled"] = _authSettings.CasEnabled;
            ViewData["EntraIdEnabled"] = _authSettings.EntraIdEnabled;

            return View("Welcome");
        }

        private static readonly string[] _heroKeys =
        {
            "svm_building",
            "vetmed_admin",
            "ophthalmology",
            "guinea_pig",
            "horse_foal",
        };

        private static string PickRandomHeroKey()
        {
            return _heroKeys[Random.Shared.Next(_heroKeys.Length)];
        }

        // Url.IsLocalUrl accepts app-relative "~/..." URLs, but browsers and CAS don't
        // understand the "~", so resolve "~/..." to "{PathBase}/..." before validating or
        // redirecting. Leaves all other values (including null) unchanged.
        private string? NormalizeAppRelativeUrl(string? returnUrl)
            => returnUrl != null && returnUrl.StartsWith("~/") ? Request.PathBase.Value + returnUrl[1..] : returnUrl;

        // The ReturnUrl contract shared by every auth entry point (/welcome, /login, /CasLogin), so the
        // three cannot drift apart: the URL must be local, must not point back at an auth entry point,
        // and must not carry a dot-segment. Normalizes and strips the PathBase internally, since the
        // path guards below all compare root-relative paths.
        // internal (not private) so the shared guard is unit-testable via InternalsVisibleTo.
        internal bool IsSafeReturnUrl(string? returnUrl)
        {
            // Browsers treat "\" as "/", so "/Effort\..\api" would dodge the dot-segment split below.
            if (!Url.IsLocalUrl(returnUrl) || returnUrl.Contains('\\'))
            {
                return false;
            }

            var path = StripPathBase(NormalizeAppRelativeUrl(returnUrl), Request.PathBase.Value);
            return !IsAuthEntryPath(path) && !ContainsDotSegment(path);
        }

        // Everything before the query or fragment: the ReturnUrl guards all classify on the path alone.
        private static string PathWithoutQuery(string url)
        {
            int cut = url.IndexOfAny(['?', '#']);
            return cut >= 0 ? url[..cut] : url;
        }

        // The auth entry points, which must never be a ReturnUrl: /welcome, /login and /entralogin
        // would redirect-loop, and the provider callbacks (/caslogin, /signin-entra) would re-enter
        // a ticket/code handler with no ticket or code and reject a user who just signed in
        // successfully.
        private static readonly string[] _authEntryPaths =
            ["/welcome", "/login", "/entralogin", "/caslogin", "/signin-entra", "/signout-entra"];

        // internal (not private) so the redirect-loop guard is unit-testable via InternalsVisibleTo.
        internal static bool IsAuthEntryPath(string? url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return false;
            }

            var path = PathWithoutQuery(url).TrimEnd('/');

            return _authEntryPaths.Contains(path, StringComparer.OrdinalIgnoreCase);
        }

        // Browsers resolve dot-segments before issuing the request, and the URL spec counts the
        // percent-encoded spellings too: "%2e" is ".", and ".%2e"/"%2e."/"%2e%2e" are "..", all
        // ASCII case-insensitive.
        private static readonly string[] _dotSegments = [".", "..", "%2e", "%2e%2e", ".%2e", "%2e."];

        // The Vue guard rejects "../" and any "%2e" outright (RequireLogin.ts). Match it here: a
        // ReturnUrl like "/Effort/../api/x" passes IsLocalUrl and the root-relative /api check, but the
        // browser resolves it to "/api/x" after the CAS round trip and dumps the user on a JSON 401.
        // internal (not private) so it is unit-testable via InternalsVisibleTo.
        internal static bool ContainsDotSegment(string? url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return false;
            }

            return PathWithoutQuery(url)
                .Split('/')
                .Any(segment => _dotSegments.Contains(segment, StringComparer.OrdinalIgnoreCase));
        }

        // Controllers under web/Areas live in the "Viper.Areas.<Area>.…" namespace. Deriving the area
        // set from controller namespaces (rather than the [Area] route value) covers every area —
        // including SPA areas whose controllers are API-only and carry no [Area] attribute — and needs
        // no hand-maintained list: add an area the usual way and it is picked up automatically.
        private const string AreaNamespacePrefix = "Viper.Areas.";

        // Reference type (not a tuple) so the field assignment below is atomic: a multi-word struct
        // could be read torn by a concurrent request mid-write.
        private sealed record AreaNameCache(ActionDescriptorCollection Source, HashSet<string> Areas);

        // Cached per descriptor collection: the collection is immutable and replaced wholesale
        // (new instance) only when endpoints change, so the area set is derived once instead of
        // per anonymous /welcome request. Benign race: concurrent first requests may each compute
        // the set; last writer wins with an identical result.
        private static AreaNameCache? _areaNamesCache;

        // The set of top-level area names (e.g. "Effort", "ClinicalScheduler"). Used to tell an area
        // landing page ("/Effort" → splash) apart from a deep link ("/Effort/Reports" → CAS).
        private static HashSet<string> GetAreaNames(IActionDescriptorCollectionProvider actionDescriptorProvider)
        {
            var descriptors = actionDescriptorProvider.ActionDescriptors;
            var cache = _areaNamesCache;
            if (cache == null || !ReferenceEquals(cache.Source, descriptors))
            {
                var areas = descriptors.Items
                    .OfType<ControllerActionDescriptor>()
                    .Select(d => AreaFromControllerNamespace(d.ControllerTypeInfo.Namespace))
                    .Where(area => area != null)
                    .Select(area => area!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                cache = new AreaNameCache(descriptors, areas);
                _areaNamesCache = cache;
            }

            return cache.Areas;
        }

        // Extracts the area segment from a controller namespace, e.g. "Viper.Areas.Effort.Controllers"
        // → "Effort". Returns null for non-area namespaces. internal so it is unit-testable.
        internal static string? AreaFromControllerNamespace(string? ns)
        {
            if (ns == null || !ns.StartsWith(AreaNamespacePrefix, StringComparison.Ordinal))
            {
                return null;
            }

            var rest = ns[AreaNamespacePrefix.Length..];
            int dot = rest.IndexOf('.');
            var area = dot >= 0 ? rest[..dot] : rest;
            return area.Length == 0 ? null : area;
        }

        // The welcome splash is reserved for passive arrivals: the bare site root or a top-level
        // area landing page (a single path segment matching a registered area). Anything deeper is
        // a deep link that should bypass the interstitial. Null/empty ReturnUrl is the front door.
        // internal (not private) so the classifier is unit-testable via InternalsVisibleTo.
        internal static bool IsSplashTarget(string? url, ISet<string> areaNames)
        {
            if (string.IsNullOrEmpty(url))
            {
                return true;
            }

            // A sendBackTo target (VIPER 1 hand-off) is a deep link even when it lands on an area root.
            int queryStart = url.IndexOf('?');
            if (queryStart >= 0 && QueryHelpers.ParseQuery(url[queryStart..]).ContainsKey("sendBackTo"))
            {
                return false;
            }

            var path = PathWithoutQuery(url).Trim('/');

            if (path.Length == 0)
            {
                return true;
            }

            if (path.Contains('/'))
            {
                return false;
            }

            return areaNames.Contains(path);
        }

        // Routing is case-insensitive, so the /api guard must be too; matching on a segment
        // boundary keeps non-API paths that merely start with "api" (e.g. "/apiary") out of
        // the guard. internal (not private) so it is unit-testable via InternalsVisibleTo.
        internal static bool IsApiPath(string url)
        {
            if (!url.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return url.Length == 4 || url[4] is '/' or '?' or '#';
        }

        // Removes the application's PathBase prefix (e.g. "/2" in a subpath deployment) from a return
        // URL so the splash classifier and label resolver can treat it as root-relative. Matches on a
        // segment boundary so "/2" never strips from an unrelated "/22/...". Returns the URL unchanged
        // when there is no base to strip (e.g. local dev, where PathBase is empty).
        // internal (not private) so it is unit-testable via InternalsVisibleTo.
        internal static string? StripPathBase(string? url, string? pathBase)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(pathBase))
            {
                return url;
            }

            if (url.StartsWith(pathBase, StringComparison.OrdinalIgnoreCase)
                && (url.Length == pathBase.Length || url[pathBase.Length] is '/' or '?' or '#'))
            {
                return url[pathBase.Length..];
            }

            return url;
        }

        [Route("/[action]/")]
        [Authorize(Policy = "2faAuthentication")]
        [Permission(Allow = "SVMSecure")]
        public IActionResult Policy()
        {
            return View();
        }

#pragma warning disable S6967 // Action filter override doesn't receive model-bound data
        public override async Task OnActionExecutionAsync(ActionExecutingContext context,
                                         ActionExecutionDelegate next)
#pragma warning restore S6967
        {
            // The splash pages render without the layout, so the nav query would be wasted on every
            // anonymous arrival (including each cookie challenge funnelled through /welcome).
            var action = context.ActionDescriptor.RouteValues["action"];
            var rendersSplash = action is nameof(Welcome) or nameof(SignInProblem)
                || (action == nameof(Index) && User.Identity?.IsAuthenticated != true);
            if (!rendersSplash)
            {
                ViewData["ViperLeftNav"] = Nav();
            }
            await base.OnActionExecutionAsync(context, next);
        }

        private NavMenu Nav()
        {
            var menu = new LeftNavMenu(_viperContext, _rapsContext).GetLeftNavMenus(friendlyName: "viper-home")?.FirstOrDefault();
            if (menu != null)
            {
                ConvertNavLinksForDevelopment(menu);
            }
            return menu ?? new NavMenu("", new List<NavMenuItem>());
        }

        /// <summary>
        /// Login function -- sends the user to a sign-in provider, no VIEW
        /// </summary>
        /// <remarks>
        /// Provider-aware so every existing "Log in" link keeps working across the CAS to Entra ID
        /// cutover. With a single provider enabled this goes straight to it; with both enabled
        /// there is nothing sensible to pick, so it hands off to the welcome splash, which is the
        /// chooser.
        /// </remarks>
        [Route("/[action]")]
        [AllowAnonymous]
        [SearchExclude]
#pragma warning disable S6967 // Action only reads ReturnUrl and provider, no model binding required
        public IActionResult Login([FromQuery] string? ReturnUrl = null, [FromQuery] LoginProviders? provider = null)
#pragma warning restore S6967
        {
            // An explicit provider (the welcome screen's buttons) always wins, and must, or the
            // chooser's own CAS button would bounce straight back to the chooser.
            var forcedProvider = provider is LoginProviders.Cas or LoginProviders.EntraId ? provider : null;

            if (forcedProvider != null && !_authSettings.EnabledProviders.HasFlag(forcedProvider.Value))
            {
                return NotFound();
            }

            // Resolved before dispatching so the /api 401 contract holds identically no matter
            // which provider this request ends up at, including the hand-off to the chooser.
            if (!TryResolveLoginReturnUrl(ReturnUrl, out var returnUrl))
            {
                return Unauthorized();
            }

            // Forward only the validated URL; the app-root default is implied, so leave it off the query.
            var forwardUrl = returnUrl == (Request.PathBase.Value ?? string.Empty) ? null : returnUrl;

            if (forcedProvider == LoginProviders.EntraId
                || (forcedProvider == null && !_authSettings.CasEnabled))
            {
                // No picker from here, however the user arrived. Entra signs a single signed-in
                // account straight through and raises its own picker only when several match,
                // which is what we want; the splash's switch-account link is the way to override.
                return RedirectToAction(nameof(EntraLogin), new { ReturnUrl = forwardUrl });
            }

            if (forcedProvider == null && _authSettings.HasProviderChoice)
            {
                return RedirectToAction(nameof(Welcome), new { ReturnUrl = forwardUrl });
            }

            var authorizationEndpoint = _settings.CasBaseUrl + "login?service=" + WebUtility.UrlEncode(BuildRedirectUri(new PathString("/CasLogin")) + "?ReturnUrl=" + WebUtility.UrlEncode(returnUrl));

            return new RedirectResult(authorizationEndpoint);
        }

        /// <summary>
        /// Entra ID login -- challenges the OpenID Connect handler, no VIEW
        /// </summary>
        [Route("/[action]")]
        [AllowAnonymous]
        [SearchExclude]
#pragma warning disable S6967 // Action only reads ReturnUrl and selectAccount, no model binding required
        public IActionResult EntraLogin(
            [FromQuery] string? ReturnUrl = null,
            [FromQuery] bool selectAccount = false)
#pragma warning restore S6967
        {
            if (!_authSettings.EntraIdEnabled)
            {
                return NotFound();
            }

            if (!TryResolveLoginReturnUrl(ReturnUrl, out var returnUrl))
            {
                return Unauthorized();
            }

            // No /CasLogin counterpart is needed: the OIDC handler owns its callback path, carries
            // RedirectUri through the OAuth state, and redirects there itself once the shared
            // cookie is issued.
            var properties = new AuthenticationProperties
            {
                RedirectUri = string.IsNullOrEmpty(returnUrl) ? Url.Content("~/") : returnUrl
            };

            if (selectAccount)
            {
                // Set only by the "use a different account" link. Without it a user whose other
                // account is the last one Entra still holds gets signed back into it silently,
                // with nothing offering a choice. Forging the flag costs an attacker an account
                // picker, so it needs no protection. The handler reads this parameter itself, so
                // no redirect event is involved; suppressing domain_hint for it does need one.
                properties.SetParameter(OpenIdConnectParameterNames.Prompt, "select_account");
            }

            return Challenge(properties, EntraIdClaimMapper.AuthenticationScheme);
        }

        // Resolves where to send the user after a successful sign-in, shared by every provider so
        // the ReturnUrl rules cannot drift between them. Returns false when the target is an /api
        // path, which must get a 401 rather than be bounced through an interactive login.
        private bool TryResolveLoginReturnUrl(string? requestedReturnUrl, out string returnUrl)
        {
            // Resolve app-relative "~/..." before validating, so the /api guard below cannot be
            // bypassed and we never forward an invalid browser URL to a provider.
            requestedReturnUrl = NormalizeAppRelativeUrl(requestedReturnUrl);

            // Off-site targets fall back to the app root: the OIDC handler would follow one as an
            // open redirect, and CasLogin's LocalRedirect would throw on it after a good sign-in.
            if (!IsSafeReturnUrl(requestedReturnUrl))
            {
                requestedReturnUrl = null;
            }

            // Default to the application root under the deployed PathBase ("" locally, "/2" on TEST/PROD).
            var appRoot = Request.PathBase.Value ?? string.Empty;
            returnUrl = string.IsNullOrEmpty(requestedReturnUrl) ? appRoot : requestedReturnUrl;

            // Strip the PathBase (e.g. "/2") before the /api guard so a base-prefixed
            // "/2/api/..." ReturnUrl can't slip past this root-relative check.
            var apiCheckUrl = StripPathBase(returnUrl, Request.PathBase.Value);
            if (apiCheckUrl != null && IsApiPath(apiCheckUrl))
            {
                return false;
            }

            // A local URL outside the PathBase would land in VIPER 1 on TEST/PROD.
            if (!IsUnderPathBase(returnUrl))
            {
                returnUrl = appRoot;
            }

            return true;
        }

        // True when a local URL stays inside this app: always locally (no PathBase), and on TEST/PROD
        // only under "/2". Uses StripPathBase's segment-boundary match, so "/22/..." is outside.
        private bool IsUnderPathBase(string? url)
        {
            var pathBase = Request.PathBase.Value;
            return string.IsNullOrEmpty(pathBase) || StripPathBase(url, pathBase) != url;
        }

        [Route("/[action]")]
        [SearchExclude]
        public IActionResult RefreshSession()
        {
            SessionTimeoutService.UpdateSessionTimeout(_viperContext);
            return Ok(SessionTimeoutService.GetSessionTimeout(_viperContext));
        }

        [Route("/GetSessionTimeout")]
        [SearchExclude]
        public IActionResult GetSessionTimeout()
        {
            var timeout = SessionTimeoutService.GetSessionTimeout(_viperContext);
            if (timeout == null)
            {
                return NotFound();
            }
            var secondsLeft = Math.Max(0, (int)(timeout.SessionTimeoutDateTime - DateTime.Now).TotalSeconds);
            return Ok(new
            {
                sessionTimeoutDateTime = timeout.SessionTimeoutDateTime,
                secondsUntilTimeout = secondsLeft,
                loginId = timeout.LoginId
            });
        }

        /// <summary>
        /// CAS Login function -- redirects to original page, no VIEW
        /// </summary>
        [Route("/[action]")]
        [AllowAnonymous]
        [SearchExclude]
        public async Task<IActionResult> CasLogin([FromQuery] string? ticket = null, [FromQuery] string? ReturnUrl = null)
        {
            if (!_authSettings.CasEnabled)
            {
                // A CAS round trip in flight at the cutover restarts on the enabled provider.
                return RedirectToAction(nameof(Login), new { ReturnUrl });
            }

            return await AuthenticateCasLogin(ticket, ReturnUrl);
        }

        //TODO - consider implementing IP restrictions on this method to only allow emulation from in school or on VPN locations
        /// <summary>
        /// Emulate a user
        /// </summary>
        /// <param name="loginId">The login id of the user we are emulating</param>
        [Route("/[action]/{loginId}")]
        [Authorize(Policy = "2faAuthentication")]
        [Permission(Allow = "SVMSecure.SU")]
        public IActionResult EmulateUser(string loginId)
        {
            AaudUser? emulatedUser = _userHelper.GetByLoginId(_aAUDContext, loginId);

            string? trueLoginId = _userHelper.GetCurrentUser()?.LoginId;

            if (emulatedUser != null && trueLoginId != null)
            {
                var protector = HttpHelper.DataProtectionProvider?.CreateProtector("Viper.Emulation", trueLoginId);

                if (protector != null && emulatedUser.LoginId != null)
                {
                    string encryptedEmulatedLoginId = protector.Protect(emulatedUser.LoginId);

                    // set emulating cached item to expire after 30 minutes of inactivity
                    HttpHelper.Cache?.Set(ClaimsTransformer.EmulationCacheNamePrefix + trueLoginId, encryptedEmulatedLoginId, (new MemoryCacheEntryOptions().SetSlidingExpiration(TimeSpan.FromMinutes(30))));
                    return new RedirectResult("~/");
                }

            }

            return new RedirectResult("~/Error");

        }

        /// <summary>
        /// Clears the emulation cache for the user
        /// </summary>
        [Route("/[action]")]
        public IActionResult ClearEmulation()
        {
            AaudUser? user = _userHelper.GetTrueCurrentUser();
            string? trueLoginId = user?.LoginId;

            if (trueLoginId != null && HttpHelper.Cache != null)
            {
                HttpHelper.Cache.Remove(ClaimsTransformer.EmulationCacheNamePrefix + trueLoginId);
            }

            return new RedirectResult("~/");
        }

        /// <summary>
        /// Clears the cache
        /// </summary>
        [Route("/[action]")]
        [Authorize(Roles = "VMDO SVM-IT", Policy = "2faAuthentication")]
#pragma warning disable S3011 // Reflection used to access internal MemoryCache entries - intentional for cache clearing
        public IActionResult ClearCache()
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var entries = HttpHelper.Cache?.GetType().GetField("_entries", flags)?.GetValue(HttpHelper.Cache);
#pragma warning restore S3011

            if (entries is IDictionary cacheEntries)
            {
                foreach (string key in cacheEntries.Keys)
                {
                    HttpHelper.Cache?.Remove(key);
                }

            }

            return new RedirectResult("~/");
        }

        /// <summary>
        /// Error page. When no statusCode is provided, shows general error.
        /// When statusCode is provided (e.g., /Error/404), shows appropriate status page.
        /// </summary>
        /// <param name="statusCode">HTTP status code (optional)</param>
        [Route("/[action]")]
        [Route("/[action]/{statusCode:int}")]
        [AllowAnonymous]
        // Anti-forgery is irrelevant here: the error page is anonymous, binds one int? route
        // value, and mutates no state. Requiring a token would break the 404/500 handler,
        // which is re-executed on requests that never carried one.
#pragma warning disable S4502 // Disabling CSRF protections is security-sensitive
        [IgnoreAntiforgeryToken]
#pragma warning restore S4502
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [SearchExclude]
#pragma warning disable S6967 // Error handler uses simple route parameter, not form data requiring validation
        public IActionResult Error(int? statusCode = null)
#pragma warning restore S6967
        {
            ViewBag.errorMessage = HttpContext.Items["ErrorMessage"];

            if (statusCode.HasValue)
            {
                string? viewName;
                switch (statusCode)
                {
                    case 403:
                        Response.StatusCode = 403;
                        viewName = statusCode.ToString();
                        break;
                    default:
                        viewName = "StatusCode";
                        break;
                }

                return View(viewName, (HttpStatusCode)statusCode.Value);
            }

            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        /// <summary>
        /// Where a failed Entra sign-in lands. Offers the account picker, since a plain retry would
        /// silently reuse whichever account Entra still holds.
        /// </summary>
        /// <param name="reason"><see cref="EntraIdClaimMapper.NoAccountReason"/> when the account has no AAUD user.</param>
        [Route("/[action]")]
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [SearchExclude]
#pragma warning disable S6967 // Reads one optional query value, no model binding required
        public IActionResult SignInProblem([FromQuery] string? reason = null)
#pragma warning restore S6967
        {
            ViewData["NoAccount"] = string.Equals(reason, EntraIdClaimMapper.NoAccountReason, StringComparison.Ordinal);
            // The page is anonymous, so a CAS-only environment can still reach it; EntraLogin 404s there.
            ViewData["EntraIdEnabled"] = _authSettings.EntraIdEnabled;
            return View();
        }

        /// <summary>
        /// Logout function -- clears the local session then signs out of the provider, no VIEW
        /// </summary>
        /// <remarks>
        /// POST only, so a third-party page cannot sign a user out with an &lt;img&gt; tag. Callers
        /// post a form rather than fetch, because the response is a redirect the browser has to
        /// follow to reach the provider's sign-out.
        /// Anonymous callers are let through: a session already ended (front-channel logout,
        /// expiry) would otherwise be challenged, signed back in, and returned by GET to a 405.
        /// </remarks>
        [HttpPost]
        [AllowAnonymous]
#pragma warning disable S4502 // Validated in the action for signed-in callers; the filter can't tell them apart
        [IgnoreAntiforgeryToken]
#pragma warning restore S4502
        [Route("/[action]")]
        [SearchExclude]
        public async Task<IActionResult> Logout()
        {
            // Already signed out. The token was issued to the old identity so it can't validate,
            // and a forged anonymous logout has nothing to end.
            if (User.Identity?.IsAuthenticated != true)
            {
                return LocalRedirect("~/");
            }

            try
            {
                await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return BadRequest();
            }

            _userHelper.ClearCachedRolesAndPermissions(_userHelper.GetCurrentUser());

            // Read the provider off the principal before signing out, while the claims still exist.
            var signedInWithEntraId = string.Equals(
                User.FindFirst(ClaimTypes.AuthenticationMethod)?.Value,
                EntraIdClaimMapper.AuthenticationMethod,
                StringComparison.Ordinal);
            var logoutHint = User.FindFirst(EntraIdClaimMapper.LoginHintClaimType)?.Value;

            SecurityAudit.Log(HttpContext, SecurityAudit.SignOut, User,
                User.FindFirst(ClaimTypes.AuthenticationMethod)?.Value);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (signedInWithEntraId)
            {
                if (_authSettings.EntraIdEnabled)
                {
                    // Federated sign-out. Without it the Entra session outlives the VIPER cookie
                    // and the next sign-in silently reuses it, which looks like logout did nothing.
                    var properties = new AuthenticationProperties { RedirectUri = Url.Content("~/") };

                    if (!string.IsNullOrWhiteSpace(logoutHint))
                    {
                        // Names the account being ended, so a user with two signed in is not asked
                        // which. Sessions predating the claim just omit it and behave as before.
                        properties.Items[EntraIdClaimMapper.LogoutHintPropertyKey] = logoutHint;
                    }

                    return SignOut(properties, EntraIdClaimMapper.AuthenticationScheme);
                }

                // Entra was switched off while this cookie was still valid, so its handler is no
                // longer registered and the end_session endpoint is unreachable; the upstream Entra
                // session has to age out on its own. Falling through to CAS logout would be wrong:
                // this user never had a CAS session to end.
                return LocalRedirect("~/");
            }

            if (!_authSettings.CasEnabled)
            {
                // CAS has been switched off, so there is no CAS session left to end. This also
                // covers a stale CAS cookie still in flight after the cutover.
                return LocalRedirect("~/");
            }

            // Send homepage link after CAS logout
            var returnUrl = WebUtility.UrlEncode(_publicUrl.BaseUrl);
            return new RedirectResult(_settings.CasBaseUrl + "logout?service=" + returnUrl);
        }

        [Route("/[action]")]
        [SearchExclude]
        public IActionResult MyPermissions()
        {
            var u = _userHelper.GetCurrentUser();
            if (u != null)
            {
                ViewData["Permissions"] = _userHelper.GetAllPermissions(_rapsContext, u)
                    .OrderBy(p => p.Permission)
                    .ToList();

                ViewData["Roles"] = _userHelper.GetRoles(_rapsContext, u)
                    .OrderBy(r => r.Role)
                    .ToList();

                ViewData["Has2FA"] = DuoAuthenticationRequirement.HasDuoAuthentication(HttpContext.User);
            }
            return View();
        }

        /// <summary>
        /// Utility function for creating redirect URLs. Built from the configured canonical
        /// origin, never the request Host, so a forged Host cannot poison a CAS callback.
        /// </summary>
        /// <param name="targetPath"></param>
        /// <returns>Compiled URL</returns>
        private string BuildRedirectUri(string targetPath)
        {
            return _publicUrl.BuildUrl(targetPath);
        }

        /// <summary>
        /// Processes the CAS login and sets the user
        /// </summary>
        private async Task<IActionResult> AuthenticateCasLogin(string? ticket, string? returnUrl)
        {
            string service = WebUtility.UrlEncode(BuildRedirectUri(Request.Path) + "?ReturnUrl=" + WebUtility.UrlEncode(returnUrl));

            var client = _clientFactory.CreateClient("CAS");

            try
            {
                var response = await client.GetAsync(_settings.CasBaseUrl + "p3/serviceValidate?ticket=" + ticket + "&service=" + service, HttpContext.RequestAborted);
                response.EnsureSuccessStatusCode();

                var responseBody = await response.Content.ReadAsStringAsync();
                var doc = XDocument.Parse(responseBody);

                var serviceResponse = doc.Element(_ns + "serviceResponse");
                var successNode = serviceResponse?.Element(_ns + "authenticationSuccess");
                var userNode = successNode?.Element(_ns + "user");
                var validatedUserName = userNode?.Value;

                // Log the sanitized CAS response when no username comes back, to help diagnose unexpected 403 (Access Denied) errors
                if (string.IsNullOrEmpty(validatedUserName))
                {
                    HttpHelper.Logger.Log(LogLevel.Warn, "No username. CAS response: " + LogSanitizer.SanitizeString(doc.ToString()));
                    SecurityAudit.LogSignInFailed(HttpContext, null,
                        "CAS: " + serviceResponse?.Element(_ns + "authenticationFailure")?.Attribute("code")?.Value);
                }

                if (!string.IsNullOrEmpty(validatedUserName))
                {
                    var claimsIdentity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, validatedUserName), new Claim(ClaimTypes.NameIdentifier, validatedUserName), new Claim(ClaimTypes.AuthenticationMethod, "CAS") }, CookieAuthenticationDefaults.AuthenticationScheme);

                    // successNode is guaranteed non-null here: validatedUserName is derived from successNode?.Element(user)?.Value.
                    XElement? attributesNode = successNode!.Element(_ns + "attributes");
                    if (attributesNode != null)
                    {
                        foreach (string attributeName in _casAttributesToCapture)
                        {
                            foreach (var element in attributesNode.Elements(_ns + attributeName))
                            {
                                claimsIdentity.AddClaim(new Claim(element.Name.LocalName, element.Value));
                            }
                        }
                    }

                    var user = new ClaimsPrincipal(claimsIdentity);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, user);

                    // Same contract as /welcome and /login. This is the redirect the browser actually
                    // follows after CAS, so a ReturnUrl that arrived via a hand-crafted service URL
                    // (bypassing those two) is dropped here too.
                    if (!IsSafeReturnUrl(returnUrl))
                    {
                        returnUrl = null;
                    }

                    // "~/" (not "/") so a subpath deployment ("/2") lands on the app root, not the domain root.
                    return new LocalRedirectResult(!String.IsNullOrWhiteSpace(returnUrl) ? returnUrl : "~/");
                }
            }
            // CAS timed out past the retry policy, is down, or answered garbage: audit it, then fail as before.
            catch (TimeoutRejectedException)
            {
                SecurityAudit.LogSignInFailed(HttpContext, null, "CAS: ProviderTimeout");
                throw;
            }
            catch (HttpRequestException)
            {
                SecurityAudit.LogSignInFailed(HttpContext, null, "CAS: ProviderError");
                throw;
            }
            catch (XmlException)
            {
                SecurityAudit.LogSignInFailed(HttpContext, null, "CAS: ProviderError");
                throw;
            }
            catch (TaskCanceledException ex)
            {
                // usually caused because the user aborts the page load (HttpContext.RequestAborted)
                HttpHelper.Logger.Log(LogLevel.Info, ex, "TaskCanceledException during CAS login");
                if (!HttpContext.RequestAborted.IsCancellationRequested)
                {
                    SecurityAudit.LogSignInFailed(HttpContext, null, "CAS: ProviderTimeout");
                }
            }

            return new ForbidResult();
        }
    }
}
