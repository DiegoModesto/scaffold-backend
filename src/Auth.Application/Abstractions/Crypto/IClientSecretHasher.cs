using Auth.Domain.M2MClients;

namespace Auth.Application.Abstractions.Crypto;

public interface IClientSecretHasher
{
    ClientSecretHash Hash(string secret);

    bool Verify(string secret, ClientSecretHash hash);
}
