using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ReturnsExtensions;
using Viper.Models.AAUD;
using Viper.Services;

namespace Viper.test.Services;

/// <summary>
/// Unit tests for EmailService.
/// SMTP is substituted, so no test opens a socket.
/// </summary>
public class EmailServiceTests
{
    private readonly ILogger<EmailService> _loggerMock;
    private readonly IHostEnvironment _hostEnvironmentMock;
    private readonly IHttpContextAccessor _httpContextAccessorMock;
    private readonly IUserHelper _userHelperMock;
    private readonly ISmtpClient _smtpClientMock;
    private readonly ILogger _sentLogMock;
    private readonly ILoggerFactory _loggerFactoryMock;

    public EmailServiceTests()
    {
        _loggerMock = Substitute.For<ILogger<EmailService>>();
        _hostEnvironmentMock = Substitute.For<IHostEnvironment>();
        _httpContextAccessorMock = Substitute.For<IHttpContextAccessor>();
        _userHelperMock = Substitute.For<IUserHelper>();
        _smtpClientMock = Substitute.For<ISmtpClient>();
        _sentLogMock = Substitute.For<ILogger>();
        _loggerFactoryMock = Substitute.For<ILoggerFactory>();
        _loggerFactoryMock.CreateLogger(EmailService.SentLogName).Returns(_sentLogMock);

        _hostEnvironmentMock.EnvironmentName.Returns("Development");
    }

    private EmailService CreateService(EmailSettings? settings = null)
    {
        settings ??= new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            DefaultFromAddress = "test@example.com",
            UseMailpit = true
        };

        return new EmailService(
            Options.Create(settings),
            _loggerMock,
            _hostEnvironmentMock,
            _httpContextAccessorMock,
            _userHelperMock,
            _loggerFactoryMock)
        {
            SmtpClientFactory = () => _smtpClientMock
        };
    }

    private void AssertSentTo(string address) =>
        _smtpClientMock.Received(1).SendAsync(
            Arg.Is<MailKit.ISendRequest>(r => r.Message.To.Mailboxes.Single().Address == address),
            Arg.Any<CancellationToken>());

    private List<string> SentLogMessages() =>
        _sentLogMock.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ILogger.Log))
            .Select(c => c.GetArguments()[2]?.ToString() ?? "")
            .ToList();

    private void AssertNothingSent() =>
        _smtpClientMock.DidNotReceiveWithAnyArgs().SendAsync(default(MailKit.ISendRequest)!);

    [Fact]
    public async Task SendMultipartEmailAsync_NoBody_ThrowsArgumentException()
    {
        // Arrange
        var service = CreateService();

        // Act & Assert - ArgumentException should NOT be wrapped (it's a programming error)
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendMultipartEmailAsync("recipient@example.com", "Subject", null));
    }

    [Fact]
    public async Task SendEmailAsync_ValidAddresses_DevModeSkipsWhenMailpitUnavailable()
    {
        // Arrange
        _smtpClientMock.ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new SocketException((int)SocketError.ConnectionRefused)));
        var service = CreateService();

        // Act - In dev mode with Mailpit, connection failures are silently skipped
        await service.SendEmailAsync("recipient@example.com", "Subject", "<p>Body</p>");

        // Assert
        AssertNothingSent();
        Assert.Empty(SentLogMessages());
    }

    [Fact]
    public async Task SendEmailAsync_Sent_WritesSubjectAndRecipientToEmailLog()
    {
        var service = CreateService();

        await service.SendEmailAsync("recipient@example.com", "Weekly report", "<p>Body</p>");

        var entry = Assert.Single(SentLogMessages());
        Assert.Contains("Weekly report", entry);
        Assert.Contains("recipient@example.com", entry);
    }

    [Fact]
    public async Task SendEmailAsync_SubjectWithPipe_EscapesDelimiterInEmailLog()
    {
        var service = CreateService();

        await service.SendEmailAsync("recipient@example.com", "A|B/C", "<p>Body</p>");

        var entry = Assert.Single(SentLogMessages());
        Assert.DoesNotContain("|", entry);
        Assert.Contains("A\u00A6B/C", entry);
    }

    public static TheoryData<Exception> DisconnectFailures => new()
    {
        new IOException("connection reset"),
        new SocketException((int)SocketError.ConnectionReset),
        new SmtpCommandException(SmtpErrorCode.UnexpectedStatusCode, SmtpStatusCode.ServiceNotAvailable, "QUIT rejected"),
        new SmtpProtocolException("unexpected reply to QUIT")
    };

    [Theory]
    [MemberData(nameof(DisconnectFailures))]
    public async Task SendEmailAsync_DisconnectFailsAfterSend_SucceedsAndLogsTheSend(Exception failure)
    {
        _smtpClientMock.DisconnectAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(failure));
        // Outside Development, so the Mailpit skip can't swallow a SocketException.
        _hostEnvironmentMock.EnvironmentName.Returns("Production");
        var service = CreateService();

        // Throwing here would make callers retry a message the relay already accepted.
        await service.SendEmailAsync("recipient@example.com", "Weekly report", "<p>Body</p>");

        Assert.Single(SentLogMessages());
        _loggerMock.Received(1).Log(LogLevel.Warning, Arg.Any<EventId>(), Arg.Any<object>(), failure,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public void GetConfigurationStatus_ReturnsExpectedFormat()
    {
        // Arrange
        var settings = new EmailSettings
        {
            SmtpHost = "mail.example.com",
            SmtpPort = 587,
            EnableSsl = true,
            UseMailpit = false
        };
        var service = CreateService(settings);

        // Act
        var status = service.GetConfigurationStatus();

        // Assert
        Assert.Contains("mail.example.com:587", status);
        Assert.Contains("SSL: True", status);
    }

    [Fact]
    public void GetConfigurationStatus_MailpitMode_IndicatesMailpit()
    {
        // Arrange
        var settings = new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            UseMailpit = true
        };
        var service = CreateService(settings);

        // Act
        var status = service.GetConfigurationStatus();

        // Assert
        Assert.Contains("Mailpit", status);
    }

    [Fact]
    public async Task SendEmailAsync_RedirectEnabled_NoUser_SuppressesEmail()
    {
        // Arrange
        var settings = new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            UseMailpit = true,
            RedirectToCurrentUser = true
        };
        _userHelperMock.GetCurrentUser().ReturnsNull();
        var service = CreateService(settings);

        // Act - should not throw, email is silently suppressed
        await service.SendEmailAsync("recipient@example.com", "Subject", "<p>Body</p>");

        // Assert - redirect lookup ran, nothing was sent
        _userHelperMock.Received(1).GetCurrentUser();
        AssertNothingSent();
    }

    [Fact]
    public async Task SendEmailAsync_RedirectEnabled_WithUser_RedirectsToCurrentUser()
    {
        // Arrange
        var settings = new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            UseMailpit = true,
            RedirectToCurrentUser = true
        };
        var currentUser = new AaudUser { MailId = "testuser@ucdavis.edu" };
        _userHelperMock.GetCurrentUser().Returns(currentUser);
        var service = CreateService(settings);

        // Act
        await service.SendEmailAsync("original@example.com", "Test Subject", "<p>Body</p>");

        // Assert
        AssertSentTo("testuser@ucdavis.edu");
    }

    [Fact]
    public async Task SendEmailAsync_RedirectEnabled_MailIdWithoutDomain_AppendsDomain()
    {
        // Arrange
        var settings = new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            UseMailpit = true,
            RedirectToCurrentUser = true
        };
        // MailId without @domain - should append @ucdavis.edu
        var currentUser = new AaudUser { MailId = "testuser" };
        _userHelperMock.GetCurrentUser().Returns(currentUser);
        var service = CreateService(settings);

        // Act
        await service.SendEmailAsync("original@example.com", "Test Subject", "<p>Body</p>");

        // Assert
        AssertSentTo("testuser@ucdavis.edu");
    }

    [Fact]
    public async Task SendEmailAsync_RedirectDisabled_SendsToOriginalRecipient()
    {
        // Arrange
        var settings = new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            UseMailpit = true,
            RedirectToCurrentUser = false
        };
        var service = CreateService(settings);

        // Act
        await service.SendEmailAsync("recipient@example.com", "Subject", "<p>Body</p>");

        // Assert - GetCurrentUser should NOT be called when redirect is disabled
        _userHelperMock.DidNotReceive().GetCurrentUser();
        AssertSentTo("recipient@example.com");
    }

    [Fact]
    public async Task SendEmailAsync_UseMailpitFalse_RedirectEnabled_NoUser_SuppressesWithoutSmtpAttempt()
    {
        // Arrange - mirrors TEST environment: UseMailpit=false, RedirectToCurrentUser=true
        var settings = new EmailSettings
        {
            SmtpHost = "localhost",
            SmtpPort = 1025,
            UseMailpit = false,
            RedirectToCurrentUser = true
        };
        _userHelperMock.GetCurrentUser().ReturnsNull();
        var service = CreateService(settings);

        // Act - no exception should be thrown; email is suppressed before SMTP attempt
        await service.SendEmailAsync("recipient@example.com", "Subject", "<p>Body</p>");

        // Assert - redirect lookup ran, SMTP was never contacted
        _userHelperMock.Received(1).GetCurrentUser();
        _ = _smtpClientMock.DidNotReceive().ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), Arg.Any<CancellationToken>());
    }
}
