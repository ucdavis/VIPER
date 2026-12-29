using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Amazon;
using Amazon.Extensions.NETCore.Setup;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using DotNetEnv;
using Joonasw.AspNetCore.SecurityHeaders;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
// dotnet format reports IDE0005 here, but the build disagrees: removing this using breaks
// OpenIdConnectEvents at the bottom of the file with CS0246. The analyzer misses the reference
// because it sits in a static local function below the top-level statements.
#pragma warning disable IDE0005
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
#pragma warning restore IDE0005
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NLog;
using NLog.Web;
using Polly;
using Polly.Extensions.Http;
using Polly.Timeout;
using QuestPDF.Infrastructure;
using Scrutor;
using Viper;
using Viper.Areas.CMS.Services;
using Viper.Areas.Effort;
using Viper.Areas.Effort.Data;
using Viper.Areas.Effort.Services.Harvest;
using Viper.Areas.Eval.Data;
using Viper.Areas.Personnel;
using Viper.Areas.RAPS.Services;
using Viper.Areas.ReportBuilder;
using Viper.Areas.ReportBuilder.Services;
using Viper.Classes;
using Viper.Classes.HealthChecks;
using Viper.Classes.Scheduler;
using Viper.Classes.SQLContext;
using Viper.Classes.Utilities;
using Viper.Controllers;
using Viper.EmailTemplates.Services;
using Viper.Services;
using Web;
using Web.Authorization;
using LoadOptions = System.Xml.Linq.LoadOptions;

// Load .env.local for local development only (multiple-instance support)
// Avoid loading in production - guard by ASPNETCORE_ENVIRONMENT.
var envPath = Path.Join(Directory.GetCurrentDirectory(), "../.env.local");
var aspNetEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
if (string.Equals(aspNetEnv, "Development", StringComparison.OrdinalIgnoreCase)
    && File.Exists(envPath))
{
    Env.Load(envPath);
}

// Centralized SPA application names to avoid duplication
string[] VueAppNames = { "CAHFS", "ClinicalScheduler", "CMS", "Computing", "CTS", "Effort", "Eval", "Students", "Personnel", "Reports" };

var builder = WebApplication.CreateBuilder(args);
string awsCredentialsFilePath = Directory.GetCurrentDirectory() + "\\awscredentials.xml";

// Configure QuestPDF for the whole process. Must run before any export
// service generates a PDF; assigning at startup covers every export.
QuestPDF.Settings.License = LicenseType.Community;
// QuestPDF 2026.9 defaults would throw on user-entered text outside bundled Lato (e.g. CJK names).
QuestPDF.Settings.UseSystemFonts = true;
QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;

// Early init of NLog to allow startup and exception logging, before host is built
var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

try
{

    builder.Configuration.SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
        .AddJsonFile("appsettings." + builder.Environment.EnvironmentName + ".json", optional: true, reloadOnChange: true)
        .AddEnvironmentVariables();

    if (File.Exists(awsCredentialsFilePath))
    {
        SetAwsCredentials(logger);
    }

    try
    {
        // AWS Configurations
        AWSOptions awsOptions = new()
        {
            Region = RegionEndpoint.USWest1
        };
        builder.Configuration
            .AddSystemsManager("/" + builder.Environment.EnvironmentName, awsOptions)
            .AddSystemsManager("/Shared", awsOptions);
    }
    catch (Exception ex) when (ex is AmazonServiceException or AmazonClientException)
    {
        logger.Fatal(ex, "Failed to get secrets from AWS");
    }

    // Forwarded-headers wiring (Cloudflare + F5 trusted proxies). No-op
    // in Development. See ForwardedHeadersExtensions.
    builder.Services.AddViperForwardedHeaders(builder.Environment, logger);

    // Rate limiting for CMS downloads (single files + ZIP archives). See CmsDownloadRateLimiting.
    builder.Services.AddCmsDownloadRateLimiting(builder.Configuration);

    // Add services to the container.
    builder.Services.AddControllersWithViews(options =>
        {
            // Add global CSRF validation filter for POST/PUT/PATCH/DELETE requests
            options.Filters.Add<CustomAntiforgeryFilter>();
        })
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        });

    builder.Host.UseNLog();

    // No session store on purpose: nothing in the app reads HttpContext.Session, and an
    // in-process one would not survive a blue/green slot flip.

    builder.Services.AddMemoryCache();
    builder.Services.AddHttpContextAccessor();

    // State both blue/green slots must agree on (today: Entra logout revocations). Deployed
    // environments name a SQL table in ConnectionStrings:VIPER; the key is unset locally, so dev
    // keeps it in process.
    var distributedCacheTable = builder.Configuration["DistributedCache:TableName"];
    if (string.IsNullOrWhiteSpace(distributedCacheTable))
    {
        builder.Services.AddDistributedMemoryCache();
    }
    else
    {
        builder.Services.AddDistributedSqlServerCache(options =>
        {
            options.ConnectionString = builder.Configuration.GetConnectionString("VIPER");
            options.SchemaName = "dbo";
            options.TableName = distributedCacheTable;
        });
    }

    // Cross site request forgery security
    // For AJAX calls be sure to set the header name to this value and pass the antiforgery token
    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = "X-CSRF-TOKEN";
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.Name = "VIPER.Antiforgery";
    });

    // How long a sign-in cookie stays usable, and therefore how long a revoked Entra session has
    // to be remembered for the revocation to mean anything.
    var authCookieLifetime = TimeSpan.FromHours(12);

    builder.Services.AddSingleton(sp =>
        new EntraSessionRevocationStore(
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<IDistributedCache>(),
            authCookieLifetime));

    // Setup the shared sign-in cookie. Both CAS and Entra ID sign in to this same cookie, so a
    // session looks identical downstream no matter which provider issued it.
    var authenticationBuilder = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.Cookie.Name = "VIPER.Authentication.UCD";
            options.LoginPath = new PathString("/welcome");
            options.AccessDeniedPath = new PathString("/Error/403");
            options.ExpireTimeSpan = authCookieLifetime;

            var defaultCookieEvents = new CookieAuthenticationEvents();
            options.Events = new CookieAuthenticationEvents
            {
                // Both providers end here, so this is the one place every sign-in passes.
                OnSignedIn = context =>
                {
                    SecurityAudit.Log(context.HttpContext, SecurityAudit.SignIn,
                        context.Principal,
                        context.Principal?.FindFirst(ClaimTypes.AuthenticationMethod)?.Value);
                    return Task.CompletedTask;
                },

                OnRedirectToAccessDenied = context =>
                {
                    if (!SecurityAudit.SignInFailedThisRequest(context.HttpContext))
                    {
                        SecurityAudit.Log(context.HttpContext, SecurityAudit.AccessDenied,
                            context.HttpContext.User);
                    }
                    return defaultCookieEvents.RedirectToAccessDenied(context);
                },

                OnCheckSlidingExpiration = SessionTimeoutController.DoNotSlideCookie,

                // Front-channel logout cannot clear this cookie itself: Entra frames the logout URL
                // on its own origin, and a SameSite=Lax cookie is neither sent nor accepted in that
                // context. So the sign-out is recorded server side and enforced here instead, on
                // the next request the cookie is presented for. CAS sessions carry no sid and skip
                // the lookup entirely.
                OnValidatePrincipal = async context =>
                {
                    var sessionId = context.Principal?
                        .FindFirst(EntraIdClaimMapper.SessionIdClaimType)?.Value;

                    if (string.IsNullOrEmpty(sessionId))
                    {
                        return;
                    }

                    var revocations = context.HttpContext.RequestServices
                        .GetRequiredService<EntraSessionRevocationStore>();

                    if (await revocations.IsRevokedAsync(sessionId, context.HttpContext.RequestAborted))
                    {
                        SecurityAudit.Log(context.HttpContext, SecurityAudit.RevokedSessionRejected,
                            context.Principal, "Entra front-channel logout");
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme);
                        return;
                    }

                    // The anonymous front-channel endpoint only honours ids seen on a live cookie.
                    await revocations.NoteActiveAsync(sessionId, context.HttpContext.RequestAborted);
                }
            };
        });

    // Add CAS settings from appSettings configuration
    builder.Services.Configure<CasSettings>(builder.Configuration.GetSection("Cas"));

    // Canonical public origin for CAS callbacks and other outward-facing links. Validated on
    // start so a deployed environment fails fast instead of falling back to the request Host.
    builder.Services.AddOptions<PublicUrlOptions>()
        .Bind(builder.Configuration.GetSection(PublicUrlOptions.SectionName))
        .ValidateOnStart();
    builder.Services.AddSingleton<IValidateOptions<PublicUrlOptions>, PublicUrlOptionsValidator>();
    builder.Services.AddSingleton<IPublicUrlService, PublicUrlService>();

    // Login providers this environment offers. Deployed environments run one; "Both" puts a
    // choice on the splash for local development and testing.
    builder.Services.Configure<AuthenticationSettings>(builder.Configuration.GetSection("Authentication"));
    builder.Services.Configure<EntraIdSettings>(
        builder.Configuration.GetSection(EntraIdSettings.SectionName));

    // Relays a front-channel logout to VIPER 1. Its own client so the short timeout applies here
    // and nowhere else: this call runs inside an iframe Entra is blocking on.
    builder.Services.AddHttpClient(EntraIdSettings.FrontChannelLogoutClientName, (sp, client) =>
        client.Timeout = TimeSpan.FromSeconds(
            sp.GetRequiredService<IOptions<EntraIdSettings>>().Value.FrontChannelLogoutTimeoutSeconds));

    // Re-register the resolved set, which may be narrower than what was configured, so the app
    // never advertises a provider that failed to wire up.
    var resolvedProviders = ConfigureLoginProviders(builder, authenticationBuilder, logger);
    builder.Services.PostConfigure<AuthenticationSettings>(options => options.EnabledProviders = resolvedProviders);

    // Accepted values for the authentication-method claim. Every provider that signs in to the
    // shared cookie must appear here or its users fail the default policy on every request.
    string[] acceptedAuthenticationMethods = ["CAS", EntraIdClaimMapper.AuthenticationMethod];

    // Define authorization policies
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("SVMUser", policy => policy.RequireClaim(ClaimTypes.AuthenticationMethod, acceptedAuthenticationMethods));
        options.AddPolicy("2faAuthentication", policy => policy.RequireAuthenticatedUser().AddRequirements(new DuoAuthenticationRequirement()));

        options.DefaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireClaim(ClaimTypes.AuthenticationMethod, acceptedAuthenticationMethods)
            .Build();

        // Attribute-routed controllers are not covered by RequireAuthorization() on the conventional
        // routes, so a controller that forgets [Authorize] is public. Deny by default instead. The
        // handful that answer anonymously opt out explicitly: [AllowAnonymous] on controllers,
        // .AllowAnonymous() on endpoint mappings such as the health checks.
        options.FallbackPolicy = options.DefaultPolicy;
    });

    // Add services necessary for nonces in CSP, 32-byte nonces
    builder.Services.AddCsp(nonceByteAmount: 32);

    // Add a CAS HttpClient factory with a retry policy where requests are retried up to 3 times with a exponential backoff of 2^n seconds between attempts.
    // Each request has a timeout of 1 second and the overall will timeout after the default 100 seconds
    var retryPolicy = HttpPolicyExtensions
        .HandleTransientHttpError()
        .Or<TimeoutRejectedException>()
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

    var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(1);

    builder.Services
        .AddHttpClient("CAS")
        .AddPolicyHandler(retryPolicy)
        .AddPolicyHandler(timeoutPolicy);

    // Settings for HTTP Secure Transport Service
    // See https://aka.ms/aspnetcore-hsts
    builder.Services.AddHsts(options =>
    {
        options.Preload = false;
        options.IncludeSubDomains = false;
        options.MaxAge = TimeSpan.FromHours(1); // expand after we are confident
        options.ExcludedHosts.Add("ucdavis.edu");
        options.ExcludedHosts.Add("vetmed.ucdavis.edu");
    });

    // Settings when forcing HTTPS
    builder.Services.AddHttpsRedirection(options =>
    {
        options.RedirectStatusCode = (int)HttpStatusCode.TemporaryRedirect;
        options.HttpsPort = 443;
    });


    // Configure DbContext options with connection strings via DI
    var enableDetailedErrors = builder.Environment.EnvironmentName != "Production";

    void RegisterDbContext<TContext>(string connectionStringKey, Action<DbContextOptionsBuilder>? configure = null) where TContext : DbContext
    {
        var connStr = builder.Configuration.GetConnectionString(connectionStringKey)
            ?? throw new InvalidOperationException($"Connection string '{connectionStringKey}' not configured");
        builder.Services.AddDbContext<TContext>(options =>
        {
            // Naming the default split behavior stops EF warning on every multi-collection Include
            options.UseSqlServer(connStr, o => o
                .UseCompatibilityLevel(builder.Configuration.GetCompatibilityLevel(connectionStringKey))
                .UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery));
            if (enableDetailedErrors) options.EnableDetailedErrors();
            configure?.Invoke(options);
        });
    }

    RegisterDbContext<AAUDContext>("AAUD");
    RegisterDbContext<AcademicPersonnelContext>("AcademicPersonnel");
    RegisterDbContext<CoursesContext>("Courses");
    RegisterDbContext<CrestContext>("CREST");
    RegisterDbContext<DictionaryContext>("Dictionary");
    RegisterDbContext<LoginsContext>("Logins");
    // The interceptor evicts affected users' cached permissions on any RAPS write, whatever made it.
    RegisterDbContext<RAPSContext>("RAPS", o => o.AddInterceptors(new RapsCacheInvalidationInterceptor()));
    RegisterDbContext<VIPERContext>("VIPER");
    RegisterDbContext<ClinicalSchedulerContext>("ClinicalScheduler");
    RegisterDbContext<SISContext>("SIS");
    // Effort tables are in the VIPER database's [effort] schema.
    RegisterDbContext<EffortDbContext>("VIPER");
    // Phone tables are in the VIPER database's [phones] schema.
    RegisterDbContext<PhonesDbContext>("VIPER");
    // Report Builder tables (and the views and procedures reports read) are in the VIPER database's [report] schema.
    RegisterDbContext<ReportBuilderDbContext>("VIPER");
    RegisterDbContext<EvalHarvestDbContext>("EvalHarvest");
    RegisterDbContext<EvalDbContext>("Eval");
    RegisterDbContext<MPVoteContext>("MPVote");

    // The clock services read "now" from, so tests can fix it (EIS uses it for the academic year).
    builder.Services.AddSingleton(TimeProvider.System);

    // Register UserHelper service (must be before Scrutor to take precedence)
    builder.Services.AddScoped<IUserHelper, UserHelper>();

    // Report Builder: reads the [report] schema's shape. Not a *Service, so Scrutor skips it.
    builder.Services.AddScoped<IReportSourceMetadataReader, ReportSourceMetadataReader>();
    // Report Builder: runs report queries on VIPERReports (or VIPER). Not a *Service either.
    builder.Services.AddScoped<IReportQueryExecutor, ReportQueryExecutor>();

    // UserInfo feature: its EF contexts (equipment loans, ID cards, keys, PPS),
    // HttpClient factory, and service. See UserInfoServiceCollectionExtensions.
    builder.AddUserInfoServices(enableDetailedErrors);

    // Report Builder: reads the [report] schema's shape. Not a *Service, so Scrutor skips it.
    builder.Services.AddScoped<IReportSourceMetadataReader, ReportSourceMetadataReader>();
    // Report Builder: runs report queries on VIPERReports (or VIPER). Not a *Service either.
    builder.Services.AddScoped<IReportQueryExecutor, ReportQueryExecutor>();

    // Shared HTML sanitizer for user-authored content (CMS, CTS, ...). Thread-safe singleton.
    builder.Services.AddSingleton<IHtmlSanitizerService, HtmlSanitizerService>();

    builder.Services.Configure<EffortSettings>(builder.Configuration.GetSection("EffortSettings"));

    // Harvest phases (order matters for DI resolution, but phases self-order via Order property)
    builder.Services.AddScoped<IHarvestPhase, CrestHarvestPhase>();
    builder.Services.AddScoped<IHarvestPhase, NonCrestHarvestPhase>();
    builder.Services.AddScoped<IHarvestPhase, ClinicalHarvestPhase>();
    builder.Services.AddScoped<IHarvestPhase, FacultyHarvestPhase>();
    builder.Services.AddScoped<IHarvestPhase, CrossListHarvestPhase>();


    // Scrutor: auto-register services and validators by convention
    builder.Services.Scan(scan => scan
        .FromAssemblyOf<Program>()
        .AddClasses(classes => classes
            .InNamespaces(
                "Viper.Areas.ClinicalScheduler.Services",
                "Viper.Areas.ClinicalScheduler.Validators",
                "Viper.Areas.Students.Services",
                "Viper.Areas.Curriculum.Services",
                "Viper.Areas.Effort.Services",
                "Viper.Areas.Personnel.Services",
                "Viper.Areas.ReportBuilder.Services",
                "Viper.Areas.CMS.Services"
            )
            .Where(type => type.Name.EndsWith("Service") || type.Name.EndsWith("Validator")))
        .UsingRegistrationStrategy(RegistrationStrategy.Skip)
        .AsMatchingInterface()
        .AsSelf()
        .WithScopedLifetime());

    // Add in a custom ClaimsTransformer that injects user ROLES
    builder.Services.AddTransient<IClaimsTransformation, ClaimsTransformer>();

    if (builder.Environment.IsDevelopment())
    {
        // Database error extensions in development
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();
    }

    // Data Protection (i.e. encryption). Key ring is shared between the
    // blue/green slots when DataProtection:KeyRingPath is set; locally it
    // stays at the default per-machine location. See DataProtectionExtensions.
    builder.Services.AddViperDataProtection(builder.Configuration);

    // Add email services
    builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
    builder.Services.Configure<EmailNotificationSettings>(builder.Configuration.GetSection("EmailNotifications"));
    builder.Services.AddSingleton<IValidateOptions<EmailNotificationSettings>, EmailNotificationSettingsValidator>();
    builder.Services.AddTransient<IEmailService, EmailService>();

    // Add Razor email template rendering (must be after other DI registrations)
    builder.Services.AddRazorTemplating();
    builder.Services.AddScoped<IEmailTemplateRenderer, EmailTemplateRenderer>();

    // All health-check DI wiring lives in HealthCheckExtensions.
    builder.Services.AddViperHealthChecks(builder.Configuration, builder.Environment);

    // Middle link of the graceful-shutdown chain, pinned at the .NET 10
    // default; HangfireExtensions has the full chain note. The host has to
    // outlast Hangfire's drain, or in-flight jobs are cut off and re-queued on
    // a slot flip. Setting this here also wins over the host's built-in
    // shutdownTimeoutSeconds config key, which nothing in this repo sets.
    builder.Services.Configure<HostOptions>(options =>
        options.ShutdownTimeout = TimeSpan.FromSeconds(30));

    // Hangfire scheduler. No-op when Hangfire:Enabled is false.
    builder.Services.AddViperHangfire(builder.Configuration, logger);

    // Add HttpClient for Vite proxy (development only)
    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddHttpClient("ViteProxy", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
#pragma warning disable S4830 // Disable SSL validation for development to allow self-signed certificates
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
#pragma warning restore S4830
        });
    }


    var app = builder.Build();

    // Add Content Security Policy, except on the paths CspPolicy.IsExemptPath names.
    app.UseWhen(
        ctx => !CspPolicy.IsExemptPath(ctx.Request.Path),
        branch => branch.UseCsp(csp =>
    {
        // Legacy Razor pages need 'unsafe-eval'; the /2/vue branch below drops it. See CspPolicy.
        // Allow JavaScript from:
        csp.AllowScripts
            .FromSelf() // This domain
            .AddNonce() // Inline scripts only with Nonce
            .AllowUnsafeEval();

        // Allow connections for WebSocket HMR and legacy systems in development
        if (app.Environment.IsDevelopment())
        {
            // In development, be permissive to avoid CSP console noise
            // ASP.NET Core browser refresh uses random ports that CSP can't predict
            csp.AllowConnections
                .ToSelf()
                .ToAnywhere(); // Allow all external connections in development
        }
        else
        {
            // In production, be restrictive - only allow self and specific external services
            csp.AllowConnections
                .ToSelf()
                .To("http://localhost") // Still need legacy ColdFusion in production
                .To("https://localhost"); // Secure localhost connections
        }

        // Contained iframes can be sourced from:
        csp.AllowFrames
            .FromNowhere(); // Nowhere, no iframes allowed

        // Allow fonts to be downloaded from:
        csp.AllowFonts
            .FromSelf() // Roboto and Material Icons, self-hosted under /fonts
            .From("https://campusfont.ucdavis.edu"); // Proxima Nova - campus license forbids self-hosting

        // Allow other sites to put this in an iframe?
        csp.AllowFraming
            .FromNowhere(); // Block framing on other sites, equivalent to X-Frame-Options: DENY

        csp.AllowImages
            .FromSelf()// This domain
            .From("data:")// Allow data: images
            .From("blob:")// Allow blob: images (e.g. UserInfo's alt-photo fetch-then-createObjectURL)
            .From("https://www.google-analytics.com")
            .From("*.ucdavis.edu")
            .From("vetmed.ucdavis.edu")
            .From("viper.vetmed.ucdavis.edu")
            .From("secure.vetmed.ucdavis.edu")
            .From("secure-test.vetmed.ucdavis.edu")
            .From("*.vetmed.ucdavis.edu")
            .From("http://localhost");//viper1 typically runs on http on developer machines

        csp.AllowPlugins
            .FromNowhere(); // Plugins not allowed

        // Allow styles
        csp.AllowStyles
            .FromSelf() // This domain
            .AllowUnsafeInline(); // Allows inline CSS
    }));

    // Configure the HTTP request pipeline.

    // Add correlation ID for all environments - must be early in pipeline
    app.UseCorrelationId();

    if (!app.Environment.IsDevelopment())
    {
        app.UseForwardedHeaders();
    }

    // After forwarded headers so it records the visitor's IP, and outside the error handlers
    // so it logs each request once with its final status.
    app.UseRequestLog();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error"); // Error page for production
        // Force HTTPS, except for probes from this server: the ARR health test and the deploy
        // script call a blue/green slot on plain-HTTP localhost and cannot follow the redirect.
        app.UseWhen(
            context => !Viper.Classes.ForwardedHeadersExtensions.IsLoopbackRequest(context),
            branch => branch.UseHttpsRedirection());

        // Implement HTTP Strict Transport Security see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }
    else
    {
        app.UseDeveloperExceptionPage(); // Development error / exception page

    }

    // Re-execute bare status-code responses (403, 404, etc.) through HomeController.Error
    // so middleware that writes raw status codes — e.g. Hangfire's dashboard middleware
    // when our auth filter denies — gets the same Razor error view as the rest of the app.
    app.UseStatusCodePagesWithReExecute("/Error/{0}");

    var rewriteOptions = new RewriteOptions();

    // Add redirects and rewrites for each SPA using centralized app names
    foreach (var appName in VueAppNames)
    {
        var lowerAppName = appName.ToLower();
        var escapedLowerAppName = Regex.Escape(lowerAppName);
        var escapedAppName = Regex.Escape(appName);

        // Redirect lowercase to proper case
        rewriteOptions.AddRedirect($@"^{escapedLowerAppName}(/.*)?$", $"{appName}$1", 301);

        // Rewrite SPA routes to /2/vue paths
        rewriteOptions.AddRewrite($@"(?i)^{escapedAppName}", $"/2/vue/src/{lowerAppName}/index.html", true);
    }

    // Default-file convention for /vue (legacy path).
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        DefaultFileNames = new List<string> { "index.html" },
        FileProvider = new PhysicalFileProvider(
            Path.Join(builder.Environment.WebRootPath, "vue")),
        RequestPath = "/vue",
        RedirectToAppendTrailingSlash = true
    });

    // Serve one wwwroot folder with its own Cache-Control. The general UseStaticFiles
    // below stays header-free, since /css and /js are not content-fingerprinted and
    // must not be cached past a deploy.
    void UseCachedStaticFiles(string folder, string cacheControl) =>
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(
                Path.Join(builder.Environment.WebRootPath, folder)),
            RequestPath = $"/{folder}",
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.CacheControl = cacheControl;
                RequestLogMiddleware.MarkStaticFile(ctx);
            }
        });

    // Self-hosted fonts (Roboto, Material Icons), served with long-lived cache
    // headers. Proxima Nova is not here: it loads from campusfont.ucdavis.edu,
    // since the campus license does not allow us to host the files ourselves.
    UseCachedStaticFiles("fonts", "public, max-age=31536000, immutable"); // 1 year

    // Brand images and login photos. Not immutable like /fonts: these filenames are
    // not content-fingerprinted, so a replacement has to age out.
    UseCachedStaticFiles("images", "public, max-age=2592000"); // 30 days

    // General static files (favicon, /css, /js, etc.).
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = RequestLogMiddleware.MarkStaticFile
    });

    app.UseSitemapMiddleware();

    // Routing first so subsequent middleware can defer to a matched MVC endpoint.
    app.UseRouting();

    // Authentication runs after the static file handlers so built Vue assets skip it, but
    // before the SPA shell so the request log can name who opened a page, and before health
    // checks, Hangfire, and controllers, which need an authenticated user.
    app.UseAuthentication();

    // SPA shell serving for Vue app prefixes like /CMS, /Effort, etc.
    // Only runs when no MVC controller endpoint claimed the path, so attribute-routed
    // legacy endpoints (e.g. /CMS/Files → CMSController.Files) reach the controller
    // instead of being rewritten to the SPA shell.
    app.UseWhen(
        ctx => ctx.GetEndpoint() is null,
        branch =>
        {
            if (app.Environment.IsDevelopment())
            {
                // Dev: proxy Vue assets and SPA routes to the Vite dev server (HMR).
                branch.Use(async (context, next) =>
                {
                    if (ViteProxyHelpers.ShouldProxyToVite(context, VueAppNames))
                    {
                        try
                        {
                            var httpClientFactory = context.RequestServices.GetRequiredService<IHttpClientFactory>();
                            var httpClient = httpClientFactory.CreateClient("ViteProxy");

                            var viteUrl = ViteProxyHelpers.BuildViteUrl(context.Request.Path, context.Request.QueryString, VueAppNames);
                            var requestMessage = ViteProxyHelpers.CreateProxyRequest(context, viteUrl);
                            using var response = await httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);

                            await ViteProxyHelpers.CopyProxyResponse(context, response);
                            return;
                        }
                        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                        {
                            var viteLogger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                            viteLogger.LogDebug(ex, "Vite server not available, falling back to static files for {Path}",
                                Uri.EscapeDataString(context.Request.Path.Value ?? "unknown"));
                        }
                    }

                    await next();
                });
            }

            // Prod (and dev fallback): rewrite SPA routes to the built SPA shell,
            // then serve the static file from wwwroot/vue.
            branch.UseRewriter(rewriteOptions);
            // Only the SPA shell reaches here; under /2, assets are served above and keep the
            // permissive header, which is harmless since CSP on a subresource governs nothing.
            branch.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(
                    Path.Join(builder.Environment.WebRootPath, "vue")),
                RequestPath = "/2/vue",
                OnPrepareResponse = ctx =>
                {
                    CspPolicy.TightenForBuiltSpa(ctx);
                    RequestLogMiddleware.MarkStaticFile(ctx);
                }
            });
        });

    // After authentication so download rate-limit buckets can key on the logged-in user
    // (kinder to shared campus NAT), but before authorization so abusive traffic is
    // limited without paying the authorization cost first.
    app.UseRateLimiter();
    app.UseAuthorization();
    app.UseCookiePolicy();

    // All health-check pipeline wiring lives in HealthCheckExtensions.
    app.UseViperHealthChecks();

    // Hangfire dashboard. No-op unless AddViperHangfire actually registered.
    app.UseViperHangfire();

    // Define the default route mapping and require authentication by default (fail safe)
    app.MapControllerRoute(
        name: "areas",
        pattern: "{area}/{controller=Home}/{action=Index}").RequireAuthorization();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}").RequireAuthorization();

    // Setup the memory cache so we can use it via a simple static method
    HttpHelper.Configure(app.Services.GetService<IMemoryCache>(), app.Services.GetService<IConfiguration>(), app.Environment, app.Services.GetService<IHttpContextAccessor>(), app.Services.GetService<IAuthorizationService>(), app.Services.GetService<IDataProtectionProvider>(), app.Services.GetRequiredService<IPublicUrlService>());

#pragma warning disable S6966 // app.Run() is appropriate for main entry point, not app.RunAsync()
    app.Run();
#pragma warning restore S6966
}
#pragma warning disable CA1031 // Top-level app startup must catch any exception to log fatal and rethrow as InvalidOperationException with context for hosting platform.
catch (Exception exception)
#pragma warning restore CA1031
{
    // NLog: catch setup errors
    logger.Fatal(exception, "Stopped program because of exception");
    throw new InvalidOperationException("Application startup failed. See logs for details.", exception);
}
finally
{
    // Ensure to flush and stop internal timers/threads before application-exit (Avoid segmentation fault on Linux)
    LogManager.Shutdown();
}

// Works out which login providers this environment can actually offer, and registers the Entra ID
// handler when it is both enabled and fully configured. Returns the resolved set, which is narrower
// than the configured one when Entra is switched on without the settings to back it.
static LoginProviders ConfigureLoginProviders(WebApplicationBuilder builder, AuthenticationBuilder authenticationBuilder, Logger logger)
{
    var settings = builder.Configuration.GetSection("Authentication").Get<AuthenticationSettings>()
        ?? new AuthenticationSettings();
    var entraIdSettings = builder.Configuration.GetSection(EntraIdSettings.SectionName).Get<EntraIdSettings>()
        ?? new EntraIdSettings();

    // Configuration binds any integer onto the flags enum, so drop bits that name no provider
    // before anything downstream reads them.
    settings.EnabledProviders &= LoginProviders.Both;

    if (settings.EntraIdEnabled)
    {
        if (entraIdSettings.IsConfigured)
        {
            AddEntraIdAuthentication(authenticationBuilder, entraIdSettings);
        }
        else
        {
            // Fail loudly at startup rather than serving a sign-in button that dead-ends.
            logger.Fatal("Entra ID login is enabled but EntraId configuration is incomplete "
                + "(need TenantId and a GUID ClientId). The Entra sign-in option will not be offered.");
            settings.EnabledProviders &= ~LoginProviders.EntraId;
        }
    }

    if (settings.EnabledProviders == LoginProviders.None)
    {
        // Degrade to CAS rather than throw. Throwing here propagates out of the startup try/catch
        // and kills the host, so a half-finished Entra cutover (a blank ClientId, say)
        // would take CAS down with it and lock everyone out of the site. Serving the provider that
        // still works is strictly better than serving nothing.
        logger.Fatal("No login provider is usable, so falling back to CAS to keep the site "
            + "reachable. Check Authentication:EnabledProviders and the EntraId settings.");
        return LoginProviders.Cas;
    }

    return settings.EnabledProviders;
}

// Register the Entra ID (OpenID Connect) handler alongside CAS. It signs in to the same cookie CAS
// uses, and OnTokenValidated rewrites the principal into the claim shape the app already expects,
// so nothing downstream has to know which provider the user picked.
static void AddEntraIdAuthentication(AuthenticationBuilder authenticationBuilder, EntraIdSettings settings)
{
    const string EntraNoAccountItemKey = "viper:entra_no_account";

    authenticationBuilder.AddOpenIdConnect(EntraIdClaimMapper.AuthenticationScheme, options =>
    {
        options.Authority = settings.Authority;
        options.MetadataAddress = settings.MetadataAddress;
        options.ClientId = settings.ClientId;

        // Authorization code + PKCE with no client secret. The redirect URIs are registered on the
        // "Mobile and desktop applications" platform, which makes Entra treat the app as a public
        // client, so the code exchange is bound by the PKCE verifier alone and there is nothing to
        // rotate or leak. (The Web platform would demand a secret: AADSTS7000218.) The implicit and
        // hybrid flows are not enabled on the registration and should not be.
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.ResponseMode = OpenIdConnectResponseMode.FormPost;

        // Relative to PathBase, so the URI to register for TEST is "https://<host>/2/signin-entra".
        options.CallbackPath = new PathString(settings.CallbackPath);
        options.SignedOutCallbackPath = new PathString(settings.SignedOutCallbackPath);

        // Land on the shared cookie so CAS and Entra sessions are indistinguishable afterwards.
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

        // The access/id tokens are not used after sign-in, and keeping them would bloat the cookie.
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.MapInboundClaims = false;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.Events = new OpenIdConnectEvents
        {
            OnTokenValidated = async context =>
            {
                var loginId = EntraIdClaimMapper.ResolveLoginId(context.Principal, settings);

                if (string.IsNullOrWhiteSpace(loginId))
                {
                    // Without a kerberos id the user cannot be resolved in AAUD, so they would sign
                    // in with no roles at all. Reject instead, and log which claims did arrive.
                    var received = string.Join(", ", context.Principal?.Claims.Select(c => c.Type) ?? []);
                    HttpHelper.Logger.Log(NLog.LogLevel.Warn,
                        "Entra ID login rejected: no login id claim. Configured claim: "
                        + LogSanitizer.SanitizeString(settings.LoginIdClaim)
                        + ". Claims received: " + LogSanitizer.SanitizeString(received));

                    context.Fail("Entra ID token did not contain a usable campus login id.");
                    return;
                }

                // Entra also holds accounts that are not VIPER users, such as departmental ones like
                // svm-entra. Signed in, they would land roleless with no hint why, so refuse them here.
                var aaudContext = context.HttpContext.RequestServices.GetRequiredService<AAUDContext>();
                if (!await aaudContext.AaudUsers.AsNoTracking().AnyAsync(u => u.LoginId == loginId, context.HttpContext.RequestAborted))
                {
                    HttpHelper.Logger.Log(NLog.LogLevel.Warn,
                        "Entra ID login rejected: no AAUD user for login id "
                        + LogSanitizer.SanitizeString(loginId));

                    // Read by OnRemoteFailure, which runs later in this same callback request.
                    context.HttpContext.Items[EntraNoAccountItemKey] = loginId;
                    context.Fail("Entra ID account has no AAUD user.");
                    return;
                }

                // The two claims from the token worth keeping besides identity, and this is the
                // last point the raw token is in hand: sid is what a later front-channel logout
                // names, login_hint is what sign-out sends back as logout_hint.
                var sessionId = context.Principal?
                    .FindFirst(EntraIdClaimMapper.SessionIdClaimType)?.Value;
                var loginHint = context.Principal?
                    .FindFirst(EntraIdClaimMapper.LoginHintClaimType)?.Value;

                context.Principal = EntraIdClaimMapper.BuildPrincipal(
                    loginId,
                    EntraIdClaimMapper.HasMultifactorAuthentication(context.Principal),
                    DateTime.Now,
                    sessionId,
                    loginHint);

                // Admits the sid now, so a logout arriving before the cookie's first request still lands.
                await context.HttpContext.RequestServices
                    .GetRequiredService<EntraSessionRevocationStore>()
                    .NoteActiveAsync(sessionId, context.HttpContext.RequestAborted);
            },

            OnRedirectToIdentityProvider = context =>
            {
                // Skips Microsoft's home-realm step, where the user would otherwise type an email
                // address before being handed to the campus identity provider. There is no
                // OpenIdConnectOptions.DomainHint, so it has to be set on the outgoing message.
                //
                // Left off when a picker was asked for: domain_hint sends the browser on to
                // adfs.ucdavis.edu before the picker could render, and it hides accounts in other
                // verified domains such as ad3.ucdavis.edu. The handler has already copied Prompt
                // off the challenge properties by the time this runs, so it is the signal to read.
                var pickingAccount = string.Equals(
                    context.ProtocolMessage.Prompt, "select_account", StringComparison.Ordinal);

                if (!string.IsNullOrWhiteSpace(settings.DomainHint) && !pickingAccount)
                {
                    context.ProtocolMessage.DomainHint = settings.DomainHint;
                }

                return Task.CompletedTask;
            },

            OnRedirectToIdentityProviderForSignOut = context =>
            {
                // End the account this cookie belongs to instead of asking which, when more than
                // one is signed in. SaveTokens is off, so id_token_hint is never sent and this is
                // the only handle sign-out has. Entra ignores a UPN here: only the login_hint
                // claim's value works.
                if (context.Properties.Items.TryGetValue(
                        EntraIdClaimMapper.LogoutHintPropertyKey, out var logoutHint)
                    && !string.IsNullOrWhiteSpace(logoutHint))
                {
                    context.ProtocolMessage.SetParameter("logout_hint", logoutHint);
                }

                return Task.CompletedTask;
            },

            OnRemoteFailure = context =>
            {
                // The failure text can carry an error_description straight from the callback POST,
                // which anyone can send, so it is sanitized like any other request-supplied value.
                HttpHelper.Logger.Log(NLog.LogLevel.Warn,
                    "Entra ID remote authentication failure ("
                    + (context.Failure?.GetType().Name ?? "unknown") + "): "
                    + LogSanitizer.SanitizeString(context.Failure?.Message));

                // Swallow the raw provider error page and send the user somewhere recoverable.
                var noAccountLoginId = context.HttpContext.Items[EntraNoAccountItemKey] as string;
                SecurityAudit.LogSignInFailed(context.HttpContext, noAccountLoginId,
                    // A fixed reason, not Failure.Message: that can carry caller-supplied callback text.
                    EntraIdClaimMapper.AuthenticationMethod + ": "
                    + (noAccountLoginId != null ? "NoAaudAccount" : context.Failure?.GetType().Name ?? "RemoteAuthenticationFailed"));
                context.Response.Redirect(context.Request.PathBase + "/SignInProblem" + (noAccountLoginId != null ? "?reason=" + EntraIdClaimMapper.NoAccountReason : ""));
                context.HandleResponse();
                return Task.CompletedTask;
            }
        };
    });
}

// Try and parse the AWS credentials XML file and store it in the encrypted JSON
void SetAwsCredentials(Logger logger)
{
    XElement xAwsCredentials = XElement.Load(awsCredentialsFilePath, LoadOptions.None);

    if (!string.IsNullOrWhiteSpace(xAwsCredentials.Element("AccessKeyId")?.Value) && !string.IsNullOrWhiteSpace(xAwsCredentials.Element("SecretAccessKey")?.Value))
    {
        // grab the credentials ouf of the xml file to stor in the encrypted json file inthe profile
        var options = new CredentialProfileOptions
        {
            AccessKey = xAwsCredentials.Element("AccessKeyId")?.Value.Trim(),
            SecretKey = xAwsCredentials.Element("SecretAccessKey")?.Value.Trim()
        };

        var profile = new CredentialProfile("default", options);
        // if a region was specified in the xml then use the specified region else default to USWest1
        var regionValue = xAwsCredentials.Element("RegionEndpoint")?.Value.Trim();
        if (!string.IsNullOrWhiteSpace(regionValue))
        {
            const BindingFlags regionFieldFlags = BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase;
            profile.Region = typeof(RegionEndpoint).GetField(regionValue, regionFieldFlags)?.GetValue(null) as RegionEndpoint
                ?? RegionEndpoint.USWest1;
        }
        else
        {
            profile.Region = RegionEndpoint.USWest1;
        }
        var netSDKFile = new NetSDKCredentialsFile();
        netSDKFile.RegisterProfile(profile);

        try
        {
            File.Delete(awsCredentialsFilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Error(ex, $"COULD NOT DELETE THE AWS CREDENTIALS XML FILE (\"{awsCredentialsFilePath}\").  The file will need to be deleted manually.");
        }
    }
    else
    {
        throw new FormatException($"Could not parse AWS Credentials File: \"{awsCredentialsFilePath}\". AccessKeyId and/or SecretAccessKey are blank.");
    }
}
