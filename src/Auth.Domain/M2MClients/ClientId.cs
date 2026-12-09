using SharedKernel;

namespace Auth.Domain.M2MClients;

/// <summary>OAuth client_id of a machine-to-machine client.</summary>
public sealed record ClientId : IValueObject<string>
{
    public const int MaxLength = 200;

    private ClientId(string value) => Value = value;

    public string Value { get; }

    public static Result<ClientId> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<ClientId>(M2MClientErrors.ClientIdRequired);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<ClientId>(M2MClientErrors.ClientIdTooLong);
        }

        return new ClientId(trimmed);
    }

    public static explicit operator string(ClientId value) => value.Value;

    public override string ToString() => Value;
}
