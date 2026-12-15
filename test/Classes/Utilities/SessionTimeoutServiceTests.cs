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

            SessionTimeoutService.UpdateSessionTimeout(_context);

            Assert.Empty(_context.SessionTimeouts.AsNoTracking());
        }

        [Fact]
        public void UpdateSessionTimeout_FirstRequest_AddsTimeoutJustUnderThirtyMinutesAhead()
        {
            Configure(LoginId);
            var before = DateTime.Now;

            SessionTimeoutService.UpdateSessionTimeout(_context);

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
        public void GetSessionTimeout_ReturnsOnlyTheSignedInUsersRecord()
        {
            _context.SessionTimeouts.Add(new SessionTimeout { LoginId = LoginId, Service = "Viper2", SessionTimeoutDateTime = DateTime.Now });
            _context.SaveChanges();

            Configure(LoginId);
            var record = SessionTimeoutService.GetSessionTimeout(_context);
            Assert.NotNull(record);
            Assert.Equal(LoginId, record.LoginId);

            Configure("asmith");
            Assert.Null(SessionTimeoutService.GetSessionTimeout(_context));

            Configure(null);
            Assert.Null(SessionTimeoutService.GetSessionTimeout(_context));
        }
    }
}
