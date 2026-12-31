namespace UserPortal.Web.Services;

/// <summary>
/// Hashes and verifies passwords so they are never stored as plain text.
/// </summary>
public interface IPasswordHasher
{
    (string Hash, string Salt) Hash(string password);

    bool Verify(string password, string hash, string salt);
}
