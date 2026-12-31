using System.Security.Cryptography;
using System.Text;

namespace UserPortal.Web.Services;

/// <summary>
/// Salted SHA-256 hashing. Suitable for this browser-only demo, not for a real server.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;

    public (string Hash, string Salt) Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        return (Compute(password, salt), Convert.ToBase64String(salt));
    }

    public bool Verify(string password, string hash, string salt)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(salt))
        {
            return false;
        }

        byte[] saltBytes;
        try
        {
            saltBytes = Convert.FromBase64String(salt);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] expected = Encoding.UTF8.GetBytes(hash);
        byte[] actual = Encoding.UTF8.GetBytes(Compute(password, saltBytes));
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    private static string Compute(string password, byte[] salt)
    {
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[] input = new byte[salt.Length + passwordBytes.Length];
        salt.CopyTo(input, 0);
        passwordBytes.CopyTo(input, salt.Length);
        return Convert.ToBase64String(SHA256.HashData(input));
    }
}
