using Auth.Domain.Groups;
using Auth.Domain.Users;

namespace Auth.Infra.Database.Joins;

internal sealed class UserGroup
{
    public UserId UserId { get; init; }
    public GroupId GroupId { get; init; }
}
