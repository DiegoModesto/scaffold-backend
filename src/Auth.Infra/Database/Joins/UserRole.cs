using Auth.Domain.Roles;
using Auth.Domain.Users;

namespace Auth.Infra.Database.Joins;

internal sealed class UserRole
{
    public UserId UserId { get; init; }
    public RoleId RoleId { get; init; }
}
