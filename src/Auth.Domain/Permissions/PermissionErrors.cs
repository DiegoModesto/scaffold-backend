using SharedKernel;

namespace Auth.Domain.Permissions;

public static class PermissionErrors
{
    public static readonly Error CodeRequired = Error.Validation("Permission.CodeRequired", "Permission code is required.");

    public static readonly Error CodeTooLong = Error.Validation(
        "Permission.CodeTooLong",
        $"Permission code must be at most {PermissionCode.MaxLength} characters.");

    public static readonly Error CodeInvalid = Error.Validation(
        "Permission.CodeInvalid",
        "Permission code must not contain whitespace.");

    public static Error NotFound(PermissionId id) => Error.NotFound(
        "Permission.NotFound",
        $"The permission with id '{id}' was not found.");
}
