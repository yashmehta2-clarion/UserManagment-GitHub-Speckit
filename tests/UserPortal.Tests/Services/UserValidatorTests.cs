using UserPortal.Tests.Helpers;
using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class UserValidatorTests
{
    [Fact]
    public void ValidateProfile_WithValidInput_ReturnsNull()
    {
        Assert.Null(UserValidator.ValidateProfile(TestData.NewUserInput()));
    }

    [Theory]
    [InlineData("", "Username is required.")]
    [InlineData("   ", "Username is required.")]
    [InlineData("ab", "Username must be 3-30 characters")]
    [InlineData("has space", "Username must be 3-30 characters")]
    [InlineData("this-username-is-far-too-long-for-the-rule", "Username must be 3-30 characters")]
    public void ValidateProfile_WithInvalidUsername_ReturnsError(string username, string expectedStart)
    {
        string? error = UserValidator.ValidateProfile(TestData.NewUserInput(username: username));

        Assert.NotNull(error);
        Assert.StartsWith(expectedStart, error);
    }

    [Fact]
    public void ValidateProfile_WithMissingFullName_ReturnsError()
    {
        Assert.Equal("Full name is required.", UserValidator.ValidateProfile(TestData.NewUserInput(fullName: " ")));
    }

    [Fact]
    public void ValidateProfile_WithTooLongFullName_ReturnsError()
    {
        string tooLong = new('a', UserValidator.MaxFullNameLength + 1);

        Assert.Equal("Full name must be 100 characters or fewer.", UserValidator.ValidateProfile(TestData.NewUserInput(fullName: tooLong)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("missing@domain")]
    [InlineData("two words@example.com")]
    public void ValidateProfile_WithInvalidEmail_ReturnsError(string email)
    {
        Assert.Equal("Enter a valid email address.", UserValidator.ValidateProfile(TestData.NewUserInput(email: email)));
    }

    [Fact]
    public void ValidateProfile_WithUnknownRole_ReturnsError()
    {
        Assert.Equal("Select a valid role.", UserValidator.ValidateProfile(TestData.NewUserInput(role: (UserRole)99)));
    }

    [Fact]
    public void ValidateProfile_WithNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UserValidator.ValidateProfile(null!));
    }

    [Theory]
    [InlineData("Passw0rd")]
    [InlineData("Another1Strong")]
    public void ValidatePassword_WithStrongPassword_ReturnsNull(string password)
    {
        Assert.Null(UserValidator.ValidatePassword(password));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Ab1")]
    public void ValidatePassword_WithShortPassword_ReturnsLengthError(string? password)
    {
        Assert.Equal("Password must be at least 8 characters.", UserValidator.ValidatePassword(password));
    }

    [Theory]
    [InlineData("alllowercase1")]
    [InlineData("ALLUPPERCASE1")]
    [InlineData("NoDigitsHere")]
    public void ValidatePassword_WithWeakPassword_ReturnsComplexityError(string password)
    {
        Assert.Equal(
            "Password must contain an upper-case letter, a lower-case letter and a digit.",
            UserValidator.ValidatePassword(password));
    }
}
