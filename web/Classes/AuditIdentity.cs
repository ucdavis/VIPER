using System.Security.Claims;

namespace Viper.Classes
{
    /// <summary>
    /// Who to name in the request and security audit logs. Emulation replaces the Name claim with
    /// the emulated login but leaves NameIdentifier as the person actually signed in.
    /// </summary>
    public static class AuditIdentity
    {
        /// <summary>The login of the person signed in, even while they emulate someone else.</summary>
        public static string? Actor(ClaimsPrincipal? user) =>
            user?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user?.Identity?.Name;

        /// <summary>The emulated login while the actor is emulating someone, otherwise null.</summary>
        public static string? EmulatedUser(ClaimsPrincipal? user)
        {
            var name = user?.Identity?.Name;
            return name != null && !string.Equals(name, Actor(user), StringComparison.OrdinalIgnoreCase) ? name : null;
        }
    }
}
