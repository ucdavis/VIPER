using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Viper.Classes.SQLContext;
using Viper.Classes.Utilities;
using Viper.Models.AAUD;
using Viper.Models.VIPER;

namespace Viper.test.Classes.Utilities
{
    [Collection(HttpHelperCacheCollection.Name)]
    public sealed class SessionTimeoutServiceTests : IDisposable
    {
        private const string LoginId = "jdoe";
        private const int TimeoutSeconds = (29 * 60) + 30;

        private readonly MemoryCache _memoryCache = new(new MemoryCacheOptions());
        private readonly VIPERContext _context = new(new DbContextOptionsBuilder<VIPERContext>()
            .UseInMemoryDatabase("VIPER_" + Guid.NewGuid()).Options);

        // Clear, not dispose: HttpHelper.Cache is a process-wide static, so a disposed instance would
        // make every later test throw.
        public void Dispose()
        {
            _memoryCache.Clear();
            _context.Dispose();
        }

        // Signs in loginId (null for an anonymous request). The user is pre-cached, so no AAUD lookup runs.
        private void Configure(string? loginId, string environmentName = "Test")
        {
            var httpContext = new DefaultHttpContext
            {
                RequestServices = new ServiceCollection().BuildServiceProvider(),
                User = loginId == null
                    ? new ClaimsPrincipal(new ClaimsIdentity())
                    : new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, loginId)], "Test")),
            };
            var accessor = Substitute.For<IHttpContextAccessor>();
            accessor.HttpContext.Returns(httpContext);
            var env = Substitute.For<IWebHostEnvironment>();
            env.EnvironmentName.Returns(environmentName);

            HttpHelper.Configure(_memoryCache, null, env, accessor, null, null, null);
            if (loginId != null)
            {
                _memoryCache.Set("AaudUser-" + loginId, new AaudUser { LoginId = loginId });
            }
        }

        [Fact]
        public void UpdateSessionTimeout_AnonymousRequest_WritesNothing()
        {
            Configure(null);

            Assert.False(SessionTimeoutService.UpdateSessionTimeout(_context));

            Assert.Empty(_context.SessionTimeouts.AsNoTracking());
        }

        [Fact]
        public void UpdateSessionTimeout_FirstRequest_AddsTimeoutJustUnderThirtyMinutesAhead()
        {
            Configure(LoginId);
            var before = DateTime.Now;

            Assert.True(SessionTimeoutService.UpdateSessionTimeout(_context));

            var record = Assert.Single(_context.SessionTimeouts.AsNoTracking());
            Assert.Equal(LoginId, record.LoginId);
            Assert.Equal("Viper2", record.Service);
            Assert.InRange(record.SessionTimeoutDateTime, before.AddSeconds(TimeoutSeconds), DateTime.Now.AddSeconds(TimeoutSeconds));
        }

        [Fact]
        public void UpdateSessionTimeout_ExistingSession_ExtendsItInPlace()
        {
            Configure(LoginId);
            var stale = DateTime.Now.AddMinutes(-5);
            _context.SessionTimeouts.Add(new SessionTimeout { LoginId = LoginId, Service = "Viper2", SessionTimeoutDateTime = stale });
            _context.SaveChanges();

            SessionTimeoutService.UpdateSessionTimeout(_context);

            var record = Assert.Single(_context.SessionTimeouts.AsNoTracking());
            Assert.True(record.SessionTimeoutDateTime > DateTime.Now.AddMinutes(29), "the timeout was not extended");
        }

        [Fact]
        public void UpdateSessionTimeout_InDevelopment_UsesItsOwnServiceSoTestSessionsAreUntouched()
        {
            Configure(LoginId, "Development");
            _context.SessionTimeouts.Add(new SessionTimeout { LoginId = LoginId, Service = "Viper2", SessionTimeoutDateTime = DateTime.Now.AddMinutes(-5) });
            _context.SaveChanges();

            SessionTimeoutService.UpdateSessionTimeout(_context);

            Assert.Equal(2, _context.SessionTimeouts.AsNoTracking().Count());
            Assert.Single(_context.SessionTimeouts.AsNoTracking(), s => s.Service == "Viper2-dev");
            Assert.True(_context.SessionTimeouts.AsNoTracking().Single(s => s.Service == "Viper2").SessionTimeoutDateTime < DateTime.Now);
        }

        [Fact]
        public void GetStatus_ReadsOnlyTheSignedInUsersRecord()
        {
            _context.SessionTimeouts.Add(new SessionTimeout { LoginId = LoginId, Service = "Viper2", SessionTimeoutDateTime = DateTime.Now.AddMinutes(10) });
            _context.SaveChanges();

            Configure(LoginId);
            Assert.InRange(SessionTimeoutService.GetStatus(_context).SecondsUntilTimeout, 590, 600);

            Configure("asmith");
            Assert.InRange(SessionTimeoutService.GetStatus(_context).SecondsUntilTimeout, TimeoutSeconds - 10, TimeoutSeconds);

            Configure(null);
            Assert.Equal(0, SessionTimeoutService.GetStatus(_context).SecondsUntilTimeout);
        }

        [Fact]
        public void ToStatus_StoredRow_ReportsThatExpiryWithLocalOffset()
        {
            DateTime expiry = DateTime.Now.AddMinutes(10);

            var status = SessionTimeoutService.ToStatus(new SessionTimeout { SessionTimeoutDateTime = expiry }, authenticated: true);

            Assert.InRange(status.SecondsUntilTimeout, 590, 600);
            var parsed = DateTimeOffset.ParseExact(status.SessionTimeoutDateTime, "yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
            Assert.Equal(expiry.ToString("s"), parsed.DateTime.ToString("s"));
            Assert.Equal(TimeZoneInfo.Local.GetUtcOffset(expiry), parsed.Offset);
        }

        [Fact]
        public void ToStatus_AuthenticatedWithoutRow_GrantsFullWindow()
        {
            var status = SessionTimeoutService.ToStatus(null, authenticated: true);

            Assert.Equal(SessionTimeoutService.SessionTimeoutSeconds, status.SecondsUntilTimeout);
        }

        [Fact]
        public void ToStatus_AuthenticatedWithoutRow_IsCappedByCookieExpiry()
        {
            var status = SessionTimeoutService.ToStatus(null, authenticated: true, cookieExpiry: DateTimeOffset.UtcNow.AddMinutes(2));

            Assert.InRange(status.SecondsUntilTimeout, 110, 120);
        }

        [Fact]
        public void ToStatus_StoredRow_IsCappedByCookieExpiry()
        {
            DateTimeOffset cookieExpiry = DateTimeOffset.UtcNow.AddMinutes(2);

            var status = SessionTimeoutService.ToStatus(
                new SessionTimeout { SessionTimeoutDateTime = DateTime.Now.AddMinutes(20) }, authenticated: true, cookieExpiry);

            Assert.InRange(status.SecondsUntilTimeout, 110, 120);
            var parsed = DateTimeOffset.ParseExact(status.SessionTimeoutDateTime, "yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
            Assert.Equal(cookieExpiry.ToUnixTimeSeconds(), parsed.ToUnixTimeSeconds());
        }

        [Fact]
        public void ToStatus_Anonymous_ReportsExpired()
        {
            Assert.Equal(0, SessionTimeoutService.ToStatus(null, authenticated: false).SecondsUntilTimeout);
        }
    }
}
