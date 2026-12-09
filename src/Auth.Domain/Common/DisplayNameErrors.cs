using SharedKernel;

namespace Auth.Domain.Common;

public static class DisplayNameErrors
{
    public static readonly Error Required = Error.Validation("DisplayName.Required", "Display name is required.");

    public static readonly Error TooLong = Error.Validation(
        "DisplayName.TooLong",
        $"Display name must be at most {DisplayName.MaxLength} characters.");
}
