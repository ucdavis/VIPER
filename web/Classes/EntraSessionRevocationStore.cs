using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

// Joins the existing Web.Authorization cluster in this folder (CasSettings,
// ClaimsTransformer, PermissionAttribute) rather than the folder-derived Viper.Classes.
// ReSharper disable once CheckNamespace
namespace Web.Authorization
{
    /// <summary>
    /// Remembers Entra sessions that were signed out upstream, so the sign-in cookies they issued
    /// stop being accepted.
    /// </summary>
    /// <remarks>
    /// The sign-in cookie is self-contained: it carries the principal and is trusted on its
    /// signature alone, so ordinarily nothing on the server can invalidate one before it expires.
    /// Front-channel logout needs exactly that, and it cannot simply clear the cookie: Entra loads
    /// the logout URL in a hidden iframe on its own origin, a cross-site context where a
    /// SameSite=Lax cookie is neither sent nor accepted. A revocation list consulted on every
    /// request is what closes the gap.
    /// <para>
    /// The list lives in the distributed cache, which both blue/green slots share, so a
    /// revocation survives a slot flip or a restart and reaches a slot that has not served the
    /// session yet. The memory cache in front of it keeps active-session refreshes and known
    /// revocations off SQL, and holds a revocation if the shared store fails.
    /// </para>
    /// </remarks>
    public class EntraSessionRevocationStore
    {
        // Namespaced because both caches are shared with other features.
        private const string KeyPrefix = "entra-revoked-sid:";
        private const string ActiveKeyPrefix = "entra-active-sid:";

        // How often an active session's shared marker is rewritten. The marker outlives the cookie
        // from its last write, so a sliding cookie that keeps getting renewed stays revocable.
        private static readonly TimeSpan ActiveRefresh = TimeSpan.FromMinutes(1);

        // How much longer than the cookie a shared entry lives: one refresh interval plus a SQL
        // write at its 30 second timeout, since an expiry counts from before a slow commit.
        private static readonly TimeSpan SharedMargin = TimeSpan.FromMinutes(5);

        private static readonly byte[] Marker = [1];

        private readonly IMemoryCache _local;
        private readonly IDistributedCache _shared;
        private readonly TimeSpan _retention;

        /// <summary>Creates a store over the shared cache, fronted by the app-wide memory cache.</summary>
        /// <param name="local">The app-wide memory cache.</param>
        /// <param name="shared">The cache every instance of the app reads and writes.</param>
        /// <param name="retention">
        /// How long a revocation is remembered. Must be at least the sign-in cookie lifetime:
        /// once the cookie can no longer authenticate on its own there is nothing left to revoke,
        /// and holding the entry longer only wastes space.
        /// </param>
        public EntraSessionRevocationStore(IMemoryCache local, IDistributedCache shared, TimeSpan retention)
        {
            _local = local;
            _shared = shared;
            _retention = retention;
        }

        /// <summary>
        /// Records that a cookie carrying this session id is in use, which is what makes the id
        /// revocable. Called on every authenticated request.
        /// </summary>
        public async Task NoteActiveAsync(string? sessionId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return;
            }

            // The local entry lasts as long as the cookie, so RevokeLocally can still admit this
            // id if the shared store fails. Its value is when the shared marker was last written.
            var key = ActiveKeyPrefix + sessionId;
            if (_local.TryGetValue(key, out DateTimeOffset writtenAt)
                && DateTimeOffset.UtcNow - writtenAt < ActiveRefresh)
            {
                return;
            }

            await _shared.SetAsync(key, Marker, SharedEntry(), cancellationToken);
            _local.Set(key, DateTimeOffset.UtcNow, _retention + SharedMargin);
        }

        /// <summary>Marks an Entra session id as signed out. Ignores blank and unknown ids.</summary>
        /// <remarks>
        /// The caller is an anonymous endpoint anyone can reach. A length cap alone would still let
        /// a stranger write one lasting entry per distinct id into a cache shared with roles,
        /// permissions and photos, so only ids a live cookie has presented are admitted.
        /// </remarks>
        /// <returns>True if the session was known and is now revoked.</returns>
        public async Task<bool> RevokeAsync(string? sessionId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return false;
            }

            // Asks the shared store, not the local copy: the logout can land on a slot that has
            // never served this session.
            if (await _shared.GetAsync(ActiveKeyPrefix + sessionId, cancellationToken) is null)
            {
                return false;
            }

            await _shared.SetAsync(KeyPrefix + sessionId, Marker, SharedEntry(), cancellationToken);
            _local.Set(KeyPrefix + sessionId, true, _retention + SharedMargin);
            return true;
        }

        /// <summary>
        /// Fallback for when the shared store cannot record a revocation. Holds it in this
        /// process only, so it ends at the next restart or slot flip and the other slot never
        /// sees it. Admits only ids this process has seen on a live cookie, like
        /// <see cref="RevokeAsync"/>.
        /// </summary>
        /// <returns>True if this process had seen the session and now rejects it.</returns>
        public bool RevokeLocally(string? sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId) || !_local.TryGetValue(ActiveKeyPrefix + sessionId, out _))
            {
                return false;
            }

            _local.Set(KeyPrefix + sessionId, true, _retention + SharedMargin);
            return true;
        }

        /// <summary>True when this Entra session id has been signed out upstream.</summary>
        /// <remarks>
        /// Only a revocation is kept locally, since it is final. A "not revoked" answer is never
        /// cached, so a revocation the other slot records applies on the next request here.
        /// </remarks>
        public async Task<bool> IsRevokedAsync(string? sessionId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return false;
            }

            var key = KeyPrefix + sessionId;
            if (_local.TryGetValue(key, out _))
            {
                return true;
            }

            if (await _shared.GetAsync(key, cancellationToken) is null)
            {
                return false;
            }

            _local.Set(key, true, _retention + SharedMargin);
            return true;
        }

        // Outlives the cookie, so neither marker lapses while a cookie carrying the id is in use.
        private DistributedCacheEntryOptions SharedEntry() => new()
        {
            AbsoluteExpirationRelativeToNow = _retention + SharedMargin
        };
    }
}
