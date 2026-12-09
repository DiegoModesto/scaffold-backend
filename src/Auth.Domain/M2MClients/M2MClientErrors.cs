using SharedKernel;

namespace Auth.Domain.M2MClients;

public static class M2MClientErrors
{
    public static readonly Error InvalidSecret = Error.Forbidden(
        "M2MClient.InvalidSecret",
        "The provided client secret is invalid.");

    public static readonly Error Inactive = Error.Forbidden(
        "M2MClient.Inactive",
        "The machine-to-machine client is inactive.");

    public static readonly Error ClientIdAlreadyTaken = Error.Conflict(
        "M2MClient.ClientIdAlreadyTaken",
        "A machine-to-machine client with the same client id already exists.");

    public static readonly Error ClientIdRequired = Error.Validation(
        "M2MClient.ClientIdRequired",
        "Client id is required.");

    public static readonly Error ClientIdTooLong = Error.Validation(
        "M2MClient.ClientIdTooLong",
        $"Client id must be at most {ClientId.MaxLength} characters.");

    public static readonly Error SecretHashRequired = Error.Validation(
        "M2MClient.SecretHashRequired",
        "Client secret hash is required.");

    public static readonly Error SecretHashTooLong = Error.Validation(
        "M2MClient.SecretHashTooLong",
        $"Client secret hash must be at most {ClientSecretHash.MaxLength} characters.");

    public static Error NotFound(M2MClientId id) => Error.NotFound(
        "M2MClient.NotFound",
        $"The machine-to-machine client with id '{id}' was not found.");

    public static Error NotFound(ClientId clientId) => Error.NotFound(
        "M2MClient.NotFound",
        $"The machine-to-machine client with client id '{clientId}' was not found.");
}
