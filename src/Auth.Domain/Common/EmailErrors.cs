using SharedKernel;

namespace Auth.Domain.Common;

public static class EmailErrors
{
    public static readonly Error Required = Error.Validation("Email.Required", "E-mail is required.");

    public static readonly Error TooLong = Error.Validation(
        "Email.TooLong",
        $"E-mail must be at most {Email.MaxLength} characters.");

    public static readonly Error Invalid = Error.Validation("Email.Invalid", "E-mail is not a valid address.");
}
