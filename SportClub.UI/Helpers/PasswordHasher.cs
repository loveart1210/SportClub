using System;
using System.Security.Cryptography;
using System.Text;

namespace SportClub.UI.Helpers
{
    public static class PasswordHasher
    {
        public static string HashPassword(string password)
        {
            if (password == null)
            {
                throw new ArgumentNullException(nameof(password));
            }

            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (password == null)
            {
                throw new ArgumentNullException(nameof(password));
            }

            if (hashedPassword == null)
            {
                throw new ArgumentNullException(nameof(hashedPassword));
            }

            var computed = HashPassword(password);
            return string.Equals(computed, hashedPassword, StringComparison.Ordinal);
        }
    }
}

