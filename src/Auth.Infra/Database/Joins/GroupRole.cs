using Auth.Domain.Groups;
using Auth.Domain.Roles;

namespace Auth.Infra.Database.Joins;

internal sealed class GroupRole
{
    public GroupId GroupId { get; init; }
    public RoleId RoleId { get; init; }
}
