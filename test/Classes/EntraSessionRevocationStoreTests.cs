using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NSubstitute;
using Web.Authorization;

namespace Viper.test.Classes
{
    // This store is the only thing standing between "signed out of Entra" and "still signed in to
    // VIPER", because the sign-in cookie cannot otherwise be invalidated before it expires. A false
    // negative here leaves a session alive for up to 12 hours after the user signed out.
    public class EntraSessionRevocationStoreTests
    {
        private static IDistributedCache SharedCache() =>
            new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

        // Each store gets its own memory cache, the way each blue/green slot is its own process.
        private static EntraSessionRevocationStore Store(IDistributedCache? shared = null) =>
            new(new MemoryCache(new MemoryCacheOptions()), shared ?? SharedCache(), TimeSpan.FromHours(12));

        // The logout can reach a slot that has never served the session, and the slot that has
        // must then stop honouring the cookie.
        [Fact]
        public async Task Revoke_OnAnotherInstance_IsSeenByTheInstanceThatServedTheSession()
        {
            var shared = SharedCache();
            var servingSlot = Store(shared);
            var otherSlot = Store(shared);
            await servingSlot.NoteActiveAsync("session-a", TestContext.Current.CancellationToken);

            await otherSlot.RevokeAsync("session-a", TestContext.Current.CancellationToken);

            Assert.True(await servingSlot.IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }

        // What a slot flip or restart does: the process is new, the shared store is not.
        [Fact]
        public async Task IsRevoked_OnAFreshInstance_StillSeesAnEarlierRevocation()
        {
            var shared = SharedCache();
            var before = Store(shared);
            await before.NoteActiveAsync("session-a", TestContext.Current.CancellationToken);
            await before.RevokeAsync("session-a", TestContext.Current.CancellationToken);

            Assert.True(await Store(shared).IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }

        // A sliding cookie is renewed after its active marker was written, so a revocation kept
        // only for the cookie lifetime could lapse before the renewed cookie does.
        [Fact]
        public async Task Revoke_KeepsTheRevocationLongerThanTheCookieLifetime()
        {
            var shared = Substitute.For<IDistributedCache>();
            shared.GetAsync("entra-active-sid:session-a", Arg.Any<CancellationToken>()).Returns([1]);
            var store = new EntraSessionRevocationStore(
                new MemoryCache(new MemoryCacheOptions()), shared, TimeSpan.FromHours(12));

            await store.RevokeAsync("session-a", TestContext.Current.CancellationToken);

            await shared.Received(1).SetAsync(
                "entra-revoked-sid:session-a",
                Arg.Any<byte[]>(),
                Arg.Is<DistributedCacheEntryOptions>(o =>
                    o.AbsoluteExpirationRelativeToNow > TimeSpan.FromHours(12)),
                Arg.Any<CancellationToken>());
        }

        // A "not revoked" answer must not be remembered: the serving slot would keep accepting
        // the cookie after the other slot records the logout.
        [Fact]
        public async Task IsRevoked_AfterAnEarlierNo_SeesARevocationFromAnotherInstanceAtOnce()
        {
            var shared = SharedCache();
            var servingSlot = Store(shared);
            var otherSlot = Store(shared);
            await servingSlot.NoteActiveAsync("session-a", TestContext.Current.CancellationToken);
            Assert.False(await servingSlot.IsRevokedAsync("session-a", TestContext.Current.CancellationToken));

            await otherSlot.RevokeAsync("session-a", TestContext.Current.CancellationToken);

            Assert.True(await servingSlot.IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task RevokeLocally_SessionThisInstanceServed_IsRejectedHere()
        {
            var store = await StoreWith("session-a");

            Assert.True(store.RevokeLocally("session-a"));
            Assert.True(await store.IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }

        // The fallback is reached from the same anonymous endpoint, so it must not admit ids
        // either.
        [Fact]
        public async Task RevokeLocally_SessionNeverSeen_IsIgnored()
        {
            var store = Store();

            Assert.False(store.RevokeLocally("never-issued"));
            Assert.False(await store.IsRevokedAsync("never-issued", TestContext.Current.CancellationToken));
        }

        // Only ids a live cookie has presented are revocable, so a test that expects a revocation
        // to stick has to establish the session first.
        private static async Task<EntraSessionRevocationStore> StoreWith(params string[] activeSessionIds)
        {
            var store = Store();

            foreach (var sessionId in activeSessionIds)
            {
                await store.NoteActiveAsync(sessionId, TestContext.Current.CancellationToken);
            }

            return store;
        }

        // The endpoint is anonymous and takes the sid from the query string, so anyone can name
        // any id. A length cap alone would still let each distinct one cost a lasting cache entry.
        [Fact]
        public async Task Revoke_SessionNeverSeenOnACookie_IsIgnored()
        {
            var store = Store();

            Assert.False(await store.RevokeAsync("never-issued", TestContext.Current.CancellationToken));

            Assert.False(await store.IsRevokedAsync("never-issued", TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task IsRevoked_AfterRevoke_ReturnsTrue()
        {
            var store = await StoreWith("session-a");

            Assert.True(await store.RevokeAsync("session-a", TestContext.Current.CancellationToken));

            Assert.True(await store.IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task IsRevoked_SessionNeverRevoked_ReturnsFalse()
        {
            Assert.False(await Store().IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task Revoke_OneSession_LeavesOtherSessionsAlone()
        {
            var store = await StoreWith("session-a", "session-b");

            await store.RevokeAsync("session-a", TestContext.Current.CancellationToken);

            Assert.False(await store.IsRevokedAsync("session-b", TestContext.Current.CancellationToken));
        }

        // A CAS login has no sid, so every request it makes asks about a blank one. Answering true
        // would sign out every CAS user in the app.
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task IsRevoked_BlankSessionId_ReturnsFalse(string? sessionId)
        {
            var store = await StoreWith("session-a");
            await store.RevokeAsync("session-a", TestContext.Current.CancellationToken);

            Assert.False(await store.IsRevokedAsync(sessionId, TestContext.Current.CancellationToken));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Revoke_BlankSessionId_IsIgnored(string? sessionId)
        {
            var store = Store();

            await store.RevokeAsync(sessionId, TestContext.Current.CancellationToken);

            Assert.False(await store.IsRevokedAsync(sessionId, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task IsRevoked_IsCaseSensitive()
        {
            var store = await StoreWith("Session-A", "session-a");

            await store.RevokeAsync("Session-A", TestContext.Current.CancellationToken);

            // Entra session ids are opaque, so nothing licenses folding case: treating two
            // different ids as one would revoke a session that was never signed out.
            Assert.False(await store.IsRevokedAsync("session-a", TestContext.Current.CancellationToken));
        }
    }
}
