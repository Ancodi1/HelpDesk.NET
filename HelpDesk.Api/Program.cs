using HelpDesk.Api.Authorization;
using HelpDesk.Api.Endpoints;
using Microsoft.AspNetCore.Authorization;
using HelpDesk.Api.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using HelpDesk.Api.Data;
using HelpDesk.Api.Models;
using Npgsql;
using HelpDesk.Api.Security;
using HelpDesk.Api.Demo;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
HelpDesk.Api.Deployment.ProductionHosting.Configure(builder);

builder.Services.Configure<RouteHandlerOptions>(options =>
{
    options.ThrowOnBadRequest = false;
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddHelpDeskPasswordHashing();
builder.Services.Configure<DemoSettings>(builder.Configuration.GetSection("Demo"));
builder.Services.AddHostedService<DemoStartup>();
builder.Services.AddSingleton<RequestLimits>();
builder.Services.AddRateLimiter();
builder.Services.AddOptions<RateLimiterOptions>().Configure<RequestLimits>(RequestLimits.Configure);

builder.Services.AddSingleton<IValidateOptions<JwtSettings>, JwtSettingsValidator>();
builder.Services.AddOptions<JwtSettings>().BindConfiguration("Jwt").ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<JwtTokenIssuer>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtSettings>>((options, settings) =>
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.SaveToken = false;
        options.TokenValidationParameters = settings.Value.CreateValidationParameters();
    });

builder.Services.AddScoped<CurrentAccount>();
builder.Services.AddScoped<IAuthorizationHandler, CurrentAccountHandler>();
builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = AccessPolicies.AccountPolicy();
    options.FallbackPolicy = options.DefaultPolicy;
    options.AddPolicy(AccessPolicies.Admin, AccessPolicies.AccountPolicy(nameof(UserRole.Admin)));
    options.AddPolicy(AccessPolicies.ChangeStatus,
        AccessPolicies.AccountPolicy(nameof(UserRole.Admin), nameof(UserRole.Technician)));
});

builder.Services.AddDbContext<HelpDeskDbContext>((services, options) =>
{
    var demo = services.GetRequiredService<IOptions<DemoSettings>>().Value;
    demo.Validate();
    var connectionString = demo.Enabled
        ? new DemoTarget(demo.ConnectionString, demo.InstanceId).ConnectionString
        : builder.Configuration.GetConnectionString("DefaultConnection");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Configura ConnectionStrings:DefaultConnection mediante secretos de desarrollo o variables de entorno.");
    }

    if (!demo.Enabled)
    {
        var normalTarget = new NpgsqlConnectionStringBuilder(connectionString);
        if (normalTarget.Database == DemoTarget.Database || normalTarget.Username == DemoTarget.Username)
            throw new InvalidOperationException("La base demo solo se puede utilizar con Demo:Enabled y su configuración explícita.");
    }
    options.UseNpgsql(connectionString);
});

var app = builder.Build();

// Evita que la página de excepciones de Development refleje cabeceras o cuerpos sensibles.
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "No se pudo completar la petición." });
}));

app.UseStatusCodePages(async context =>
{
    if (context.HttpContext.Response.StatusCode == StatusCodes.Status400BadRequest)
    {
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "El cuerpo JSON de la petición no es válido."
        });
    }
});

HelpDesk.Api.Deployment.ProductionHosting.UseProductionHosting(app);
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseMiddleware<DemoMiddleware>();

app.MapSystemEndpoints();
app.MapTicketEndpoints();
app.MapUserEndpoints();
app.MapAuthenticationEndpoints();

HelpDesk.Api.Deployment.ProductionHosting.MapProductionEndpoints(app);
app.Run();

public partial class Program { }
