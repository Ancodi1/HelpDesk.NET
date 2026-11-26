using HelpDesk.Api.Authorization;
using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs;
using HelpDesk.Api.Models;
using HelpDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static HelpDesk.Api.Endpoints.UserEndpointHelpers;

namespace HelpDesk.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
    app.MapGet("/api/users", async (HelpDeskDbContext dbContext) =>
    {
        var users = await dbContext.Users.AsNoTracking().OrderBy(user => user.Id)
            .Select(user => new UserResponseDto(user.Id, user.Name, user.Email, user.Role, user.CreatedAt))
            .ToListAsync();
        return Results.Ok(users);
    }).RequireAuthorization(AccessPolicies.Admin);

    app.MapGet("/api/users/{id}", async (int id, HelpDeskDbContext dbContext, CurrentAccount account) =>
    {
        if (account.Role != UserRole.Admin && account.Id != id)
            return Results.NotFound();
        var user = await dbContext.Users.AsNoTracking().Where(user => user.Id == id)
            .Select(user => new UserResponseDto(user.Id, user.Name, user.Email, user.Role, user.CreatedAt))
            .FirstOrDefaultAsync();
        if (user is null)
            return Results.NotFound();
        return Results.Ok(user);
    }).RequireAuthorization();

    app.MapPost("/api/users", async (CreateUserDto dto, HelpDeskDbContext dbContext) =>
    {
        var error = UserValidation.Validate(dto.Name, dto.Email, dto.Role, out var email, out var role);
        if (error is not null) return Results.BadRequest(new { error });
        if (await dbContext.Users.AnyAsync(user => user.Email == email))
            return Results.Conflict(new { error = "Ya existe un usuario con ese correo electrónico." });
        // Aprovisionamiento administrativo sin credencial: no habilita acceso ni reclama cuentas existentes.
        var user = new User { Name = dto.Name!, Email = email, Role = role, CreatedAt = DateTime.UtcNow };
        dbContext.Users.Add(user);
        try { await dbContext.SaveChangesAsync(); }
        catch (DbUpdateException exception) when (IsDuplicateUserEmail(exception))
        {
            return Results.Conflict(new { error = "Ya existe un usuario con ese correo electrónico." });
        }
        return Results.Created($"/api/users/{user.Id}", ToUserResponse(user));
    }).RequireAuthorization(AccessPolicies.Admin);

    app.MapPut("/api/users/{id}", async (int id, UpdateUserDto dto, HelpDeskDbContext dbContext) =>
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        // Igual que bootstrap: serializar antes de bloquear filas, también entre instancias de la API.
        // ReadCommitted vuelve a leer los roles confirmados después de esperar al escritor anterior.
        await dbContext.Database.ExecuteSqlRawAsync("LOCK TABLE public.\"Users\" IN SHARE ROW EXCLUSIVE MODE");
        // Mismo protocolo que assignment: usuario antes de cualquier escritura de tickets.
        var user = await dbContext.Users
            .FromSqlInterpolated($"SELECT * FROM \"Users\" WHERE \"Id\" = {id} FOR NO KEY UPDATE")
            .SingleOrDefaultAsync();
        if (user is null) return Results.NotFound();
        var error = UserValidation.Validate(dto.Name, dto.Email, dto.Role, out var email, out var role);
        if (error is not null) return Results.BadRequest(new { error });
        if (await dbContext.Users.AnyAsync(other => other.Id != id && other.Email == email))
            return Results.Conflict(new { error = "Ya existe un usuario con ese correo electrónico." });
        if (user.Role == UserRole.Admin && role != UserRole.Admin &&
            !await dbContext.Users.AnyAsync(other => other.Id != id && other.Role == UserRole.Admin))
            return Results.Conflict(new
            {
                error = "No se puede cambiar el rol del último administrador.",
                code = "last_admin"
            });
        if (role == UserRole.User && await dbContext.Tickets.AnyAsync(ticket => ticket.AssignedToUserId == id))
            return Results.Conflict(new { error = "No se puede cambiar a User mientras tenga tickets asignados." });
        user.Name = dto.Name!;
        user.Email = email;
        user.Role = role;
        try
        {
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception) when (IsDuplicateUserEmail(exception))
        {
            return Results.Conflict(new { error = "Ya existe un usuario con ese correo electrónico." });
        }
        return Results.Ok(ToUserResponse(user));
    }).RequireAuthorization(AccessPolicies.Admin);
    }
}
