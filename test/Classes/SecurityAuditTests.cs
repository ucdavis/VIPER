using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Classes;

namespace Viper.test.Classes;

public class SecurityAuditTests
{
    [Fact]
    public void Log_RecordsEventUserMethodPathAndIp_Sanitized()
    {
        var logger = new CapturingLogger();
        var factory = Substitute.For<ILoggerFactory>();
        factory.CreateLogger(SecurityAudit.LoggerName).Returns(logger);

        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(factory).BuildServiceProvider()
        };
        context.Request.Method = "POST";
        context.Request.PathBase = "/2";
        context.Request.Path = "/signin-entra";
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");

        // The failure text can come from a forged callback, so a CRLF must not start a new line.
        SecurityAudit.Log(context, SecurityAudit.SignInFailed, "jdoe", "EntraId: bad\r\nSignIn admin");

        Assert.NotNull(logger.Entry);
        Assert.Equal(SecurityAudit.SignInFailed, logger.Entry["Event"]);
        Assert.Equal("jdoe", logger.Entry["UserName"]);
        Assert.Equal("EntraId: badSignIn admin", logger.Entry["Detail"]);
        Assert.Equal("POST", logger.Entry["Method"]);
        Assert.Equal("/2/signin-entra", logger.Entry["Path"]);
        Assert.Equal("203.0.113.9", logger.Entry["ClientIp"]);
    }

    [Fact]
    public void Log_WithoutRequestServices_DoesNotThrow()
    {
        // Controller unit tests call ForbidApi on a bare HttpContext.
        Assert.Null(Record.Exception(() =>
            SecurityAudit.Log(new DefaultHttpContext(), SecurityAudit.AccessDenied, "jdoe")));
    }
}
