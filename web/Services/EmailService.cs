using System.Net;
using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Viper.Classes.Utilities;

namespace Viper.Services
{
    /// <summary>
    /// Exception thrown when email sending fails due to SMTP/network errors.
    /// Distinct from InvalidOperationException to allow callers to differentiate
    /// between email send failures and other errors (e.g., template rendering).
    /// </summary>
    public class EmailSendException : Exception
    {
        public EmailSendException(string message) : base(message) { }
        public EmailSendException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Email service implementation using MailKit with Mailpit support for development.
    /// Sends multipart emails with both HTML and plaintext versions.
    /// </summary>
    public class EmailService : IEmailService
    {
        /// <summary>Logger name that nlog.config routes to the Email log folder.</summary>
        public const string SentLogName = "SmtpEmailLogger";

        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> _logger;
        private readonly ILogger _sentLog;
        private readonly IHostEnvironment _hostEnvironment;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IUserHelper _userHelper;

        public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger, IHostEnvironment hostEnvironment, IHttpContextAccessor httpContextAccessor, IUserHelper userHelper, ILoggerFactory loggerFactory)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
            _sentLog = loggerFactory.CreateLogger(SentLogName);
            _hostEnvironment = hostEnvironment;
            _httpContextAccessor = httpContextAccessor;
            _userHelper = userHelper;
        }

        /// <summary>
        /// Creates the SMTP client for each send. Tests swap in a substitute so no socket is opened.
        /// </summary>
        internal Func<ISmtpClient> SmtpClientFactory { get; init; } = () => new SmtpClient();

        public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true, string? from = null)
        {
            await SendEmailAsync(new[] { to }, subject, body, isHtml, from);
        }

        public async Task SendEmailAsync(IEnumerable<string> to, string subject, string body, bool isHtml = true, string? from = null)
        {
            if (isHtml)
            {
                // HTML email - send as multipart with auto-generated plaintext
                await SendMultipartEmailAsync(to, subject, body, textBody: null, from: from);
            }
            else
            {
                // Plaintext only
                await SendMultipartEmailAsync(to, subject, htmlBody: null, textBody: body, from: from);
            }
        }

        public async Task SendMultipartEmailAsync(string to, string subject, string? htmlBody, string? textBody = null, string? from = null)
        {
            await SendMultipartEmailAsync(new[] { to }, subject, htmlBody, textBody, from);
        }

        public async Task SendMultipartEmailAsync(IEnumerable<string> to, string subject, string? htmlBody, string? textBody = null, string? from = null)
        {
            if (string.IsNullOrEmpty(htmlBody) && string.IsNullOrEmpty(textBody))
            {
                throw new ArgumentException("At least one of htmlBody or textBody must be provided.");
            }

            var originalRecipients = to.ToList();
            var actualRecipients = originalRecipients;
            var actualSubject = subject;

            // Redirect emails to current user when configured (for non-production testing)
            string? redirectNotice = null;
            if (_emailSettings.RedirectToCurrentUser)
            {
                var currentUserEmail = GetCurrentUserEmail();
                if (!string.IsNullOrEmpty(currentUserEmail))
                {
                    actualRecipients = new List<string> { currentUserEmail };
                    actualSubject = $"[REDIRECTED] {subject}";
                    redirectNotice = BuildRedirectNotice(originalRecipients);
                    _logger.LogWarning("Email redirected from {OriginalRecipients} to current user {RedirectAddress}",
                        LogSanitizer.SanitizeString(string.Join(", ", originalRecipients)),
                        LogSanitizer.SanitizeString(currentUserEmail));
                }
                else
                {
                    _logger.LogInformation("Email suppressed (no logged-in user to redirect to): To={OriginalRecipients}, Subject='{Subject}'",
                        LogSanitizer.SanitizeString(string.Join(", ", originalRecipients)),
                        LogSanitizer.SanitizeString(subject));
                    return;
                }
            }

            using var message = new MimeMessage();
            try
            {
                message.From.Add(MailboxAddress.Parse(from ?? _emailSettings.DefaultFromAddress));

                foreach (var recipient in actualRecipients)
                {
                    message.To.Add(MailboxAddress.Parse(recipient));
                }

                message.Subject = actualSubject;

                // Build multipart body using MailKit's BodyBuilder
                var builder = new BodyBuilder();

                if (!string.IsNullOrEmpty(htmlBody))
                {
                    var finalHtmlBody = redirectNotice != null
                        ? $"{redirectNotice}<hr style=\"margin: 20px 0;\"/>{htmlBody}"
                        : htmlBody;
                    builder.HtmlBody = finalHtmlBody;
                    // Prepend redirect notice to provided plaintext body if redirecting
                    var finalTextBody = textBody != null && redirectNotice != null
                        ? $"{HtmlToTextConverter.Convert(redirectNotice)}\n{new string('=', 50)}\n\n{textBody}"
                        : textBody;
                    builder.TextBody = finalTextBody ?? HtmlToTextConverter.Convert(finalHtmlBody);
                }
                else if (!string.IsNullOrEmpty(textBody))
                {
                    var finalTextBody = redirectNotice != null
                        ? $"{HtmlToTextConverter.Convert(redirectNotice)}\n{new string('=', 50)}\n\n{textBody}"
                        : textBody;
                    builder.TextBody = finalTextBody;
                }

                message.Body = builder.ToMessageBody();
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                throw new EmailSendException($"Failed to build email message: {ex.Message}", ex);
            }

            await SendMimeMessageAsync(message);
        }

        private async Task SendMimeMessageAsync(MimeMessage message)
        {
            try
            {
                using var client = SmtpClientFactory();

                // Determine SSL/TLS options
                var secureSocketOptions = SecureSocketOptions.None;
                if (_emailSettings.EnableSsl)
                {
                    secureSocketOptions = SecureSocketOptions.StartTls;
                }

                // Mailpit and local dev typically use no TLS
                if (_hostEnvironment.IsDevelopment() && _emailSettings.UseMailpit)
                {
                    secureSocketOptions = SecureSocketOptions.None;
                }

                _logger.LogInformation("Sending email via {SmtpHost}:{SmtpPort} from {RequestContext}, Recipients: {RecipientCount}",
                    _emailSettings.SmtpHost, _emailSettings.SmtpPort, GetRequestContext(), message.To.Count);

                await client.ConnectAsync(_emailSettings.SmtpHost, _emailSettings.SmtpPort, secureSocketOptions);

                // No authentication configured - this service is designed for localhost/internal
                // SMTP relays that don't require auth. If auth is needed in the future,
                // add Username/Password settings and call client.AuthenticateAsync() here.

                await client.SendAsync(message);

                // Log on acceptance, before QUIT, so a failed disconnect can't drop the record.
                _sentLog.LogInformation("Email sent from {CallingMethod}: {Subject} to {To}",
                    GetRequestContext(),
                    SentLogField(message.Subject),
                    SentLogField(string.Join(", ", message.To.Mailboxes.Select(m => m.Address))));

                try
                {
                    await client.DisconnectAsync(true);
                }
                // The relay already accepted the message; failing here would make callers retry a delivered send.
                catch (IOException ex) { LogDisconnectFailure(ex); }
                catch (SocketException ex) { LogDisconnectFailure(ex); }
                catch (SmtpCommandException ex) { LogDisconnectFailure(ex); }
                catch (SmtpProtocolException ex) { LogDisconnectFailure(ex); }

                void LogDisconnectFailure(Exception ex) =>
                    _logger.LogWarning(ex, "SMTP disconnect failed after the message was accepted");
            }
            catch (SocketException ex)
            {
                // In development, if Mailpit is not available, log warning and continue
                if (_hostEnvironment.IsDevelopment() && _emailSettings.UseMailpit)
                {
                    _logger.LogWarning(ex, "Mailpit not available at {SmtpHost}:{SmtpPort}, skipping email",
                        _emailSettings.SmtpHost, _emailSettings.SmtpPort);
                    return;
                }

                throw new EmailSendException(
                    $"Failed to connect to SMTP server {_emailSettings.SmtpHost}:{_emailSettings.SmtpPort}", ex);
            }
            catch (SmtpCommandException ex)
            {
                throw new EmailSendException(
                    $"SMTP command failed with status {ex.StatusCode}: {ex.Message}", ex);
            }
            catch (SmtpProtocolException ex)
            {
                throw new EmailSendException(
                    $"SMTP protocol error: {ex.Message}", ex);
            }
            catch (Exception ex) when (ex is not EmailSendException)
            {
                throw new EmailSendException(
                    $"Unexpected error sending email: {ex.Message}", ex);
            }
        }

        public async Task<bool> IsServiceAvailableAsync()
        {
            try
            {
                // If using Mailpit in development, check if it's running
                if (_hostEnvironment.IsDevelopment() && _emailSettings.UseMailpit)
                {
                    return await IsMailpitAvailableAsync();
                }

                // For production, assume the SMTP server is available
                return true;
            }
            catch (Exception ex) when (ex is SocketException or ArgumentException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error checking email service availability");
                return false;
            }
        }

        public string GetConfigurationStatus()
        {
            var status = $"SMTP Host: {_emailSettings.SmtpHost}:{_emailSettings.SmtpPort}, SSL: {_emailSettings.EnableSsl}";

            if (_hostEnvironment.IsDevelopment() && _emailSettings.UseMailpit)
            {
                status += " (Mailpit for development)";
            }

            return status;
        }

        private async Task<bool> IsMailpitAvailableAsync()
        {
            try
            {
                using var tcpClient = new TcpClient();
                await tcpClient.ConnectAsync(_emailSettings.SmtpHost, _emailSettings.SmtpPort);
                return tcpClient.Connected;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        // The Email log is pipe-delimited (nlog.config smtpSentLog), so a pipe in a value would shift columns.
        // Broken bar keeps naive column splits working and, unlike '/', can't appear in an ASCII address.
        private static string SentLogField(string? value) =>
            (LogSanitizer.SanitizeString(value) ?? string.Empty).Replace('|', '\u00A6');

        private string GetRequestContext()
        {
            try
            {
                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext == null) return "Background";

                var routeValues = httpContext.Request.RouteValues;
                if (routeValues == null || routeValues.Count == 0) return "NonRouted";

                var area = routeValues["area"]?.ToString();
                var controller = routeValues["controller"]?.ToString();

                var sanitizedArea = area != null ? LogSanitizer.SanitizeString(area) : null;
                var sanitizedController = controller != null ? LogSanitizer.SanitizeString(controller) : null;

                return sanitizedArea != null ? $"{sanitizedArea}/{sanitizedController}" : sanitizedController ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string? GetCurrentUserEmail()
        {
            var user = _userHelper.GetCurrentUser();
            if (user?.MailId == null) return null;

            // MailId may or may not include @ucdavis.edu
            return user.MailId.Contains('@') ? user.MailId : $"{user.MailId}@ucdavis.edu";
        }

        private static string BuildRedirectNotice(List<string> originalRecipients)
        {
            return $"""
                <div style="background-color: #fff3cd; border: 1px solid #ffc107; padding: 15px; margin-bottom: 15px; font-family: sans-serif;">
                    <strong style="color: #856404;">⚠️ TEST EMAIL - REDIRECTED</strong>
                    <p style="margin: 10px 0 0 0; color: #856404;">
                        This email was redirected to you because you triggered it on a non-production environment.<br/>
                        <strong>Original recipient(s):</strong> {WebUtility.HtmlEncode(string.Join(", ", originalRecipients))}
                    </p>
                </div>
                """;
        }

    }

    /// <summary>
    /// Email configuration settings
    /// </summary>
    public class EmailSettings
    {
        public string SmtpHost { get; set; } = "localhost";
        public int SmtpPort { get; set; } = 25;
        public bool EnableSsl { get; set; } = false;
        public string DefaultFromAddress { get; set; } = "noreply@example.com";
        public bool UseMailpit { get; set; } = false;

        /// <summary>
        /// When true, all emails are redirected to the logged-in user's email address.
        /// Use for non-production environments to allow testers to see emails their actions generate.
        /// The original recipients are logged and added to the subject line; CC/BCC are removed.
        /// </summary>
        public bool RedirectToCurrentUser { get; set; } = false;
    }

    /// <summary>
    /// Email notification configuration for various system notifications
    /// </summary>
    public class EmailNotificationSettings
    {
        public PrimaryEvaluatorRemovedNotificationSettings PrimaryEvaluatorRemoved { get; set; } = new();
    }

    /// <summary>
    /// Configuration for primary evaluator removal notifications
    /// </summary>
    public class PrimaryEvaluatorRemovedNotificationSettings
    {
        /// <summary>
        /// List of email addresses to notify when a primary evaluator is removed
        /// </summary>
        public List<string> To { get; set; } = new();

        /// <summary>
        /// From address for the notification email
        /// </summary>
        public string From { get; set; } = "svmithelp@ucdavis.edu";

    }
}
