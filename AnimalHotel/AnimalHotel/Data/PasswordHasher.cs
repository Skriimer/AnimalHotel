using System.Security.Cryptography;
using System.Text;

namespace AnimalHotel.Data;

public static class PasswordHasher
{
    public static string CreateSalt()
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(bytes);
    }

    public static string HashPassword(string password, string saltBase64)
    {
        if (password == null) password = string.Empty;
        var salt = Convert.FromBase64String(saltBase64);
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var data = new byte[salt.Length + passwordBytes.Length];
        Buffer.BlockCopy(salt, 0, data, 0, salt.Length);
        Buffer.BlockCopy(passwordBytes, 0, data, salt.Length, passwordBytes.Length);

        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(data));
    }

    public static bool Verify(string password, string saltBase64, string expectedHashBase64)
    {
        try
        {
            var actual = Convert.FromBase64String(HashPassword(password, saltBase64));
            var expected = Convert.FromBase64String(expectedHashBase64);
            return actual.Length == expected.Length &&
                   CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }
}
