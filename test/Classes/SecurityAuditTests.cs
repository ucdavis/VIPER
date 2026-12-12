using System.Net;
using System.Security.Claims;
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
        SecurityAudit.LogSignInFailed(context, "jdoe", "EntraId: bad\r\nSignIn admin");

        Assert.NotNull(logger.Entry);
        Assert.Equal(SecurityAudit.SignInFailed, logger.Entry["Event"]);
        Assert.Equal("jdoe", logger.Entry["UserName"]);
        Assert.Equal("EntraId: badSignIn admin", logger.Entry["Detail"]);
        Assert.Equal("POST", logger.Entry["Method"]);
        Assert.Equal("/2/signin-entra", logger.Entry["Path"]);
        Assert.Equal("203.0.113.9", logger.Entry["ClientIp"]);
    }

    [Fact]
    public void Log_WhileEmulating_RecordsTheActorAndTheEmulatedUser()
    {
        var logger = new CapturingLogger();
        var factory = Substitute.For<ILoggerFactory>();
        factory.CreateLogger(SecurityAudit.LoggerName).Returns(logger);
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(factory).BuildServiceProvider(),
            // ClaimsTransformer swaps Name to the emulated login and keeps NameIdentifier.
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "student1"), new Claim(ClaimTypes.NameIdentifier, "admin1")], "test"))
        };

        SecurityAudit.Log(context, SecurityAudit.AccessDenied, context.User);

        Assert.NotNull(logger.Entry);
        Assert.Equal("admin1", logger.Entry["UserName"]);
        Assert.Equal("student1", logger.Entry["EmulatedUser"]);
    }

    [Fact]
    public void Log_SignInWhileTheRequestEmulates_TakesBothFieldsFromTheNewPrincipal()
    {
        var logger = new CapturingLogger();
        var factory = Substitute.For<ILoggerFactory>();
        factory.CreateLogger(SecurityAudit.LoggerName).Returns(logger);
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(factory).BuildServiceProvider(),
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "student1"), new Claim(ClaimTypes.NameIdentifier, "admin1")], "test"))
        };
        var signedIn = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "jdoe"), new Claim(ClaimTypes.NameIdentifier, "jdoe")], "test"));

        SecurityAudit.Log(context, SecurityAudit.SignIn, signedIn, "CAS");

        Assert.NotNull(logger.Entry);
        Assert.Equal("jdoe", logger.Entry["UserName"]);
        Assert.Null(logger.Entry["EmulatedUser"]);
    }

    [Fact]
    public void SignInFailedThisRequest_OnlyAfterASignInFailure()
    {
        var context = new DefaultHttpContext();
        SecurityAudit.Log(context, SecurityAudit.AccessDenied, context.User);
        Assert.False(SecurityAudit.SignInFailedThisRequest(context));

        SecurityAudit.LogSignInFailed(context, null, "CAS: INVALID_TICKET");
        Assert.True(SecurityAudit.SignInFailedThisRequest(context));
    }

    [Fact]
    public void Log_WithoutRequestServices_DoesNotThrow()
    {
        // Controller unit tests call ForbidApi on a bare HttpContext.
        Assert.Null(Record.Exception(() =>
            SecurityAudit.Log(new DefaultHttpContext(), SecurityAudit.AccessDenied, null)));
    }
}
