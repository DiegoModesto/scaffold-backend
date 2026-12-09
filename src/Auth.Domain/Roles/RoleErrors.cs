using SharedKernel;

namespace Auth.Domain.Roles;

public static class RoleErrors
{
    public static readonly Error NameAlreadyTaken = Error.Conflict(
        "Role.NameAlreadyTaken",
        "A role with the same name already exists in this tenant.");

    public static readonly Error NameRequired = Error.Validation("Role.NameRequired", "Role name is required.");

    public static readonly Error NameTooLong = Error.Validation(
        "Role.NameTooLong",
        $"Role name must be at most {RoleName.MaxLength} characters.");

    public static Error NotFound(RoleId id) => Error.NotFound(
        "Role.NotFound",
        $"The role with id '{id}' was not found.");
}
