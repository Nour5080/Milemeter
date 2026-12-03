namespace Milemeter.Application.Auth;

public static class PasswordRules
{
    public static string? Validate(string password) =>
        password.Length >= 8 && password.Any(char.IsLetter) && password.Any(char.IsAsciiDigit)
            ? null
            : "Password must be at least 8 characters and contain a letter and a digit.";
}
