using System.Security.Cryptography;
using Auth.Application.Abstractions.Crypto;
using Auth.Domain.M2MClients;

namespace Auth.Infra.Identity;

internal sealed class Pbkdf2ClientSecretHasher : IClientSecretHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA512;

    public ClientSecretHash Hash(string secret)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(secret, salt, Iterations, Algorithm, HashSize);

        // Fixed-size output (97 chars) is always a valid ClientSecretHash; a failure here would
        // mean this format changed, which is a programming error worth failing loudly on.
        return ClientSecretHash.Create($"{Convert.ToHexString(hash)}-{Convert.ToHexString(salt)}").Value;
    }

    public bool Verify(string secret, ClientSecretHash hash)
    {
        string[] parts = hash.Value.Split('-');
        if (parts.Length != 2)
        {
            return false;
        }

        byte[] storedHash = Convert.FromHexString(parts[0]);
        byte[] salt = Convert.FromHexString(parts[1]);

        byte[] inputHash = Rfc2898DeriveBytes.Pbkdf2(secret, salt, Iterations, Algorithm, HashSize);
        return CryptographicOperations.FixedTimeEquals(storedHash, inputHash);
    }
}
