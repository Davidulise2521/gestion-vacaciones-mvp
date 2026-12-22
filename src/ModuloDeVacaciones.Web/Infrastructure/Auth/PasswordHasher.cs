using System.Security.Cryptography;
using System.Text;

namespace ModuloDeVacaciones.Web.Infrastructure.Auth;

public static class PasswordHasher
{
    private const string StaticMvpSalt = "ConduentMX-LFT-Vacaciones-MVP-2026::";

    public static string Hash(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(StaticMvpSalt + password);
        var digest = SHA256.HashData(bytes);
        return Convert.ToHexString(digest);
    }

    public static bool Verify(string password, string expectedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(expectedHash))
        {
            return false;
        }

        var actual = Hash(password);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(actual),
            Encoding.UTF8.GetBytes(expectedHash));
    }
}
