using System.Security.Cryptography;
using System.Text;

namespace SportClub.Backend.Helpers;

public static class PasswordHasher
{
    public static string HashPassword(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}
