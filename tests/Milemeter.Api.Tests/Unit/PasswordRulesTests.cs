using Milemeter.Application.Auth;

namespace Milemeter.Api.Tests.Unit;

public class PasswordRulesTests
{
    [Theory]
    [InlineData("short1")]
    [InlineData("abcdefgh")]
    [InlineData("12345678")]
    public void Rejects_passwords_missing_length_letter_or_digit(string password)
    {
        Assert.NotNull(PasswordRules.Validate(password));
    }

    [Fact]
    public void Accepts_eight_chars_with_letter_and_digit()
    {
        Assert.Null(PasswordRules.Validate("abcdefg1"));
    }
}
