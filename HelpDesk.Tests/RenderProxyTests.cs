using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;

namespace HelpDesk.Tests;

public class RenderProxyTests
{
    [Fact]
    public async Task TrustedProxyKeepsLoginQuotasSeparateAndIgnoresPrependedSpoofedIp()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        for (var i = 0; i < 10; i++)
            Assert.Equal(400, (await Login("198.51.100.2")).Response.StatusCode);
        Assert.Equal(429, (await Login("198.51.100.2")).Response.StatusCode);
        Assert.Equal(429, (await Login("203.0.113.9, 198.51.100.2")).Response.StatusCode);
        Assert.Equal(400, (await Login("198.51.100.3")).Response.StatusCode);

        Task<HttpContext> Login(string forwardedFor) => factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
            context.Request.Host = new HostString("localhost");
            context.Request.Method = "POST";
            context.Request.Path = "/api/auth/login";
            context.Request.ContentType = "application/json";
            // Invalid JSON exercises the real limiter without accessing a database.
            context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{"));
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            context.Request.Headers["X-Forwarded-Proto"] = forwardedFor.Contains(',') ? "http, https" : "https";
        });
    }

    [Theory]
    [InlineData("192.0.2.11", "https", "198.51.100.2", "https")]
    [InlineData("192.0.2.10", "http", "", "https")]
    [InlineData("192.0.2.10", "http", "198.51.100.2", "")]
    [InlineData("192.0.2.10", "http", "192.0.2.10", "https")]
    public async Task LoginFailsClosedWithoutVerifiedClient(string peer, string scheme, string forwardedFor, string proto)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var result = await factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
            context.Request.Host = new HostString("localhost");
            context.Request.Scheme = scheme;
            context.Request.Method = "POST";
            context.Request.Path = "/api/auth/login";
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            context.Request.Headers["X-Forwarded-Proto"] = proto;
        });
        Assert.Equal(503, result.Response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("AllowedHosts", "localhost");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["AllowedHosts"] = "localhost",
                    ["Demo:Enabled"] = "false",
                    ["ReverseProxy:KnownProxies:0"] = "192.0.2.10"
                }));
            builder.ConfigureTestServices(services => services.AddJwtTestSettings());
        });

    [Theory]
    [InlineData("192.0.2.10", "https", true)]
    [InlineData("192.0.2.11", "https", false)]
    [InlineData("192.0.2.10", "http", false)]
    public async Task OnlyExplicitProxyCanRestoreHttps(string peer, string proto, bool trusted)
    {
        // Documentation-only addresses used entirely inside TestServer; no network requests.
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("AllowedHosts", "localhost");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["AllowedHosts"] = "localhost",
                    ["Demo:Enabled"] = "false",
                    ["ReverseProxy:KnownProxies:0"] = "192.0.2.10"
                }));
            builder.ConfigureTestServices(services => services.AddJwtTestSettings());
        });
        _ = factory.CreateClient();
        var result = await factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
            context.Request.Host = new HostString("localhost");
            context.Request.Method = "GET";
            context.Request.Path = "/api/health/live";
            context.Request.Headers["X-Forwarded-For"] = "198.51.100.2";
            context.Request.Headers["X-Forwarded-Proto"] = proto;
        });
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal(trusted, result.Response.Headers.ContainsKey("Strict-Transport-Security"));
        if (!trusted)
        {
            var login = await factory.Server.SendAsync(context =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
                context.Request.Host = new HostString("localhost");
                context.Request.Method = "POST";
                context.Request.Path = "/api/auth/login";
                context.Request.Headers["X-Forwarded-For"] = "198.51.100.2";
                context.Request.Headers["X-Forwarded-Proto"] = proto;
            });
            Assert.Equal(503, login.Response.StatusCode);
            Assert.Equal("no-store", login.Response.Headers.CacheControl.ToString());
        }
    }
}
