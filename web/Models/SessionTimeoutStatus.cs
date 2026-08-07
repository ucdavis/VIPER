using System.Globalization;

namespace Viper.Models
{
    /// <summary>
    /// Session expiry contract polled by the session timeout dialog.
    /// </summary>
    public class SessionTimeoutStatus
    {
        public SessionTimeoutStatus(DateTimeOffset sessionTimeout, int secondsUntilTimeout)
        {
            // Carry the offset so a client in another timezone shows the right time.
            SessionTimeoutDateTime = sessionTimeout.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
            SecondsUntilTimeout = secondsUntilTimeout;
        }

        public string SessionTimeoutDateTime { get; }

        public int SecondsUntilTimeout { get; }
    }
}
