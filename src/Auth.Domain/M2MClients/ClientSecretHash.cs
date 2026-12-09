using SharedKernel;

namespace Auth.Domain.M2MClients;

/// <summary>Hash of an M2M client secret. Never holds the plain secret.</summary>
public sealed record ClientSecretHash : IValueObject<string>
{
    public const int MaxLength = 500;

    private ClientSecretHash(string value) => Value = value;

    public string Value { get; }

    public static Result<ClientSecretHash> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<ClientSecretHash>(M2MClientErrors.SecretHashRequired);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<ClientSecretHash>(M2MClientErrors.SecretHashTooLong);
        }

        return new ClientSecretHash(trimmed);
    }

    public static explicit operator string(ClientSecretHash value) => value.Value;

    public override string ToString() => Value;
}
