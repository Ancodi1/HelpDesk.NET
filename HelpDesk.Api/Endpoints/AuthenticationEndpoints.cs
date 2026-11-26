using HelpDesk.Api.Authorization;
using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs;
using HelpDesk.Api.Models;
using HelpDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using HelpDesk.Api.Authentication;
using Microsoft.AspNetCore.Identity;
using static HelpDesk.Api.Endpoints.UserEndpointHelpers;

namespace HelpDesk.Api.Endpoints;

public static class AuthenticationEndpoints
{
    public static void MapAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
    app.MapPost("/api/auth/register", async (RegisterUserDto dto, HelpDeskDbContext dbContext,
        IPasswordHasher<User> passwordHasher) =>
    {
        var error = UserValidation.Validate(dto.Name, dto.Email, nameof(UserRole.User), out var email, out _)
            ?? PasswordValidation.Validate(dto.Password);
        if (error is not null)
            return Results.BadRequest(new { error });

        if (await dbContext.Users.AnyAsync(user => user.Email == email))
            return Results.Conflict(new { error = "Ya existe un usuario con ese correo electrónico." });

        var user = new User { Name = dto.Name!, Email = email, Role = UserRole.User, CreatedAt = DateTime.UtcNow };
        user.PasswordHash = passwordHasher.HashPassword(user, dto.Password!);
        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsDuplicateUserEmail(exception))
        {
            // El índice único resuelve también registros simultáneos con el mismo correo.
            return Results.Conflict(new { error = "Ya existe un usuario con ese correo electrónico." });
        }
        return Results.Created($"/api/users/{user.Id}", ToUserResponse(user));
    }).AllowAnonymous().RequireRateLimiting("register");

    app.MapPost("/api/auth/login", async (LoginDto dto, HelpDeskDbContext dbContext,
        IPasswordHasher<User> passwordHasher, JwtTokenIssuer tokens, HttpResponse response) =>
    {
        response.Headers.CacheControl = "no-store";
        response.Headers.Pragma = "no-cache";
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            return Results.BadRequest(new { error = "El email y la contraseña son obligatorios." });

        var email = dto.Email.Trim().ToLowerInvariant();
        if (dto.Password.Length > 128 || dto.Password.Contains('\0') || email.Length > 254 || email.Contains('\0'))
            return Results.BadRequest(new { error = "El email o la contraseña no son válidos." });

        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Email == email);
        var verified = PasswordVerificationResult.Failed;
        if (!string.IsNullOrEmpty(user?.PasswordHash))
        {
            // Un hash anterior corrupto se trata como credencial inválida, sin revelar su contenido.
            try { verified = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password); }
            catch (FormatException) { }
        }
        if (user is null || verified == PasswordVerificationResult.Failed)
            return Results.Json(new { error = "Credenciales incorrectas." }, statusCode: StatusCodes.Status401Unauthorized);

        // SuccessRehashNeeded también acredita la contraseña; no escribimos datos en este login.
        return Results.Ok(tokens.Issue(user));
    }).AllowAnonymous().RequireRateLimiting("login");
    }
}
