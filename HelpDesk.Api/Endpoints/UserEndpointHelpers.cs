using HelpDesk.Api.Authorization;
using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs;
using HelpDesk.Api.Models;
using HelpDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HelpDesk.Api.Endpoints;

internal static class UserEndpointHelpers
{
    internal static UserResponseDto ToUserResponse(User user) => new(user.Id, user.Name, user.Email, user.Role, user.CreatedAt);

    internal static bool IsDuplicateUserEmail(DbUpdateException exception) => exception.InnerException is PostgresException
    {
        SqlState: PostgresErrorCodes.UniqueViolation,
        ConstraintName: "IX_Users_Email"
    };
}
