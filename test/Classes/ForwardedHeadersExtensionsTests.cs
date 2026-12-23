using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NLog;
using ViperForwardedHeaders = Viper.Classes.ForwardedHeadersExtensions;

namespace Viper.test.Classes;

public class ForwardedHeadersExtensionsTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    public void IsLoopbackRequest_TrueForThisServer(string address)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);

        Assert.True(ViperForwardedHeaders.IsLoopbackRequest(context));
    }

    [Theory]
    [InlineData("203.0.113.7")]
    [InlineData("192.168.56.134")]
    [InlineData("::ffff:203.0.113.7")]
    public void IsLoopbackRequest_FalseForOtherAddresses(string address)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);

        Assert.False(ViperForwardedHeaders.IsLoopbackRequest(context));
    }

    [Fact]
    public void IsLoopbackRequest_FalseWhenAddressIsUnknown()
    {
        // No address means no proof the request is local, so it keeps the redirect.
        Assert.False(ViperForwardedHeaders.IsLoopbackRequest(new DefaultHttpContext()));
    }

    [Fact]
    public void ConfigureOptions_WalksTheArrHop()
    {
        var options = new ForwardedHeadersOptions();

        ViperForwardedHeaders.ConfigureOptions(
            options, ["173.245.48.0/20", "not-a-cidr"], LogManager.CreateNullLogger());

        Assert.Equal(3, options.ForwardLimit);
        Assert.Contains(IPAddress.Loopback, options.KnownProxies);
        Assert.Contains(IPAddress.IPv6Loopback, options.KnownProxies);
        Assert.Contains(IPAddress.Parse("192.168.56.134"), options.KnownProxies);
        Assert.Contains(options.KnownIPNetworks, n => n.Contains(IPAddress.Parse("173.245.48.1")));
        Assert.Equal(
            ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            options.ForwardedHeaders);
    }

    // If ARR's hop were not trusted, the middleware would stop before reading
    // X-Forwarded-For, leaving a loopback address that skips the HTTPS
    // redirect and passes the health-check IP filters.
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    public async Task ForwardedHeaders_FromArrOnLoopback_ResolvesTheClientIp(string arrAddress)
    {
        var options = new ForwardedHeadersOptions();
        ViperForwardedHeaders.ConfigureOptions(options, [], LogManager.CreateNullLogger());
        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(options));
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(arrAddress);
        context.Request.Headers["X-Forwarded-For"] = "203.0.113.7";

        await middleware.Invoke(context);

        Assert.Equal(IPAddress.Parse("203.0.113.7"), context.Connection.RemoteIpAddress);
        Assert.False(ViperForwardedHeaders.IsLoopbackRequest(context));
    }
}
