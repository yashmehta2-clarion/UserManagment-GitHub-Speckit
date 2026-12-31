using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class UserDisplayAndModelTests
{
    [Theory]
    [InlineData("John Doe", "JD")]
    [InlineData("  ada   lovelace  ", "AL")]
    [InlineData("Mary Ann Smith", "MS")]
    [InlineData("Prince", "P")]
    [InlineData("", "?")]
    [InlineData(null, "?")]
    public void Initials_ReturnsFirstAndLastInitial(string? fullName, string expected)
    {
        Assert.Equal(expected, UserDisplay.Initials(fullName));
    }

    [Theory]
    [InlineData(UserRole.Admin, "Admin", "badge-admin")]
    [InlineData(UserRole.User, "Normal user", "badge-user")]
    public void RoleLabelAndCss_MatchRole(UserRole role, string label, string css)
    {
        Assert.Equal(label, UserDisplay.RoleLabel(role));
        Assert.Equal(css, UserDisplay.RoleCss(role));
    }

    [Fact]
    public void FormatDate_UsesDayMonthYear()
    {
        var utc = new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(utc.ToLocalTime().ToString("dd MMM yyyy"), UserDisplay.FormatDate(utc));
    }

    [Fact]
    public void UserInput_FromUser_CopiesProfileButNotPassword()
    {
        var user = new User { Username = "u1", FullName = "User One", Email = "u1@example.com", Role = UserRole.Admin, PasswordHash = "h" };

        UserInput input = UserInput.FromUser(user);

        Assert.Equal("u1", input.Username);
        Assert.Equal("User One", input.FullName);
        Assert.Equal("u1@example.com", input.Email);
        Assert.Equal(UserRole.Admin, input.Role);
        Assert.Equal(string.Empty, input.Password);
    }

    [Fact]
    public void UserInput_FromUser_WithNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UserInput.FromUser(null!));
    }

    [Fact]
    public void User_Clone_ReturnsIndependentCopy()
    {
        var user = new User { FullName = "Original" };

        User copy = user.Clone();
        copy.FullName = "Copy";

        Assert.Equal("Original", user.FullName);
        Assert.Equal(user.Id, copy.Id);
    }

    [Fact]
    public void OperationResult_FactoryMethods()
    {
        Assert.True(OperationResult.Success().Succeeded);
        OperationResult failure = OperationResult.Failure("boom");
        Assert.False(failure.Succeeded);
        Assert.Equal("boom", failure.Error);
    }
}
