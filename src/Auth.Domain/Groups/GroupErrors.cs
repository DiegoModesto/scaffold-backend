using SharedKernel;

namespace Auth.Domain.Groups;

public static class GroupErrors
{
    public static readonly Error NameAlreadyTaken = Error.Conflict(
        "Group.NameAlreadyTaken",
        "A group with the same name already exists in this tenant.");

    public static readonly Error NameRequired = Error.Validation("Group.NameRequired", "Group name is required.");

    public static readonly Error NameTooLong = Error.Validation(
        "Group.NameTooLong",
        $"Group name must be at most {GroupName.MaxLength} characters.");

    public static Error NotFound(GroupId id) => Error.NotFound(
        "Group.NotFound",
        $"The group with id '{id}' was not found.");
}
