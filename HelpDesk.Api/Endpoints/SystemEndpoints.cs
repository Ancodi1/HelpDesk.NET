using HelpDesk.Api.Demo;
using Microsoft.Extensions.Options;

namespace HelpDesk.Api.Endpoints;

public static class SystemEndpoints
{
    public static void MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
    app.MapGet("/api/demo", (IOptions<DemoSettings> options, HttpResponse response) =>
    {
        response.Headers.CacheControl = "no-store";
        var demo = options.Value;
        return demo.Enabled
            ? Results.Ok((object)new { enabled = true, accounts = new[]
            {
                new { role = "User", email = DemoAccounts.UserEmail, password = demo.UserPassword },
                new { role = "Technician", email = DemoAccounts.TechnicianEmail, password = demo.TechnicianPassword }
            } })
            : Results.Ok((object)new { enabled = false });
    }).AllowAnonymous();

    app.MapGet("/api/health", () => new { status = "ok" }).AllowAnonymous();
    }
}
