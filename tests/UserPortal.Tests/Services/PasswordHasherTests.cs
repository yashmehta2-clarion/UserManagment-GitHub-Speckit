using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class PasswordHasherTests
{
    private readonly PasswordHasher hasher = new();

    [Fact]
    public void Hash_ThenVerify_WithSamePassword_ReturnsTrue()
    {
        (string hash, string salt) = hasher.Hash("Secret#123");

        Assert.True(hasher.Verify("Secret#123", hash, salt));
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
    {
        (string hash, string salt) = hasher.Hash("Secret#123");

        Assert.False(hasher.Verify("secret#123", hash, salt));
    }

    [Fact]
    public void Hash_SamePasswordTwice_UsesDifferentSalts()
    {
        (string firstHash, string firstSalt) = hasher.Hash("Secret#123");
        (string secondHash, string secondSalt) = hasher.Hash("Secret#123");

        Assert.NotEqual(firstSalt, secondSalt);
        Assert.NotEqual(firstHash, secondHash);
    }

    [Theory]
    [InlineData("", "hash", "c2FsdA==")]
    [InlineData("password", "", "c2FsdA==")]
    [InlineData("password", "hash", "")]
    public void Verify_WithMissingValue_ReturnsFalse(string password, string hash, string salt)
    {
        Assert.False(hasher.Verify(password, hash, salt));
    }

    [Fact]
    public void Verify_WithInvalidSalt_ReturnsFalse()
    {
        Assert.False(hasher.Verify("password", "hash", "not-base64!"));
    }

    [Fact]
    public void Hash_WithEmptyPassword_Throws()
    {
        Assert.Throws<ArgumentException>(() => hasher.Hash(string.Empty));
    }
}
