using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace TalentFlow.Infrastructure.Identity;

/// <summary>
/// Hasher haseł oparty o Argon2id (zamiast domyślnego PBKDF2 — decyzja Stage 6).
/// Parametry wg OWASP: m=19456 KiB, t=2, p=1; sól 16 B, hash 32 B.
/// Format samoopisujący (PHC-like) — weryfikacja działa po zmianie parametrów (zwraca SuccessRehashNeeded).
/// </summary>
public sealed class Argon2idPasswordHasher : IPasswordHasher<AppUser>
{
    private const int MemorySizeKib = 19456;
    private const int Iterations = 2;
    private const int DegreeOfParallelism = 1;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string HashPassword(AppUser user, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Compute(password, salt, MemorySizeKib, Iterations, DegreeOfParallelism, HashSize);
        return Encode(MemorySizeKib, Iterations, DegreeOfParallelism, salt, hash);
    }

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
    {
        if (!TryDecode(hashedPassword, out var m, out var t, out var p, out var salt, out var expectedHash))
            return PasswordVerificationResult.Failed;

        var actualHash = Compute(providedPassword, salt, m, t, p, expectedHash.Length);

        if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
            return PasswordVerificationResult.Failed;

        var parametersChanged = m != MemorySizeKib || t != Iterations || p != DegreeOfParallelism;
        return parametersChanged
            ? PasswordVerificationResult.SuccessRehashNeeded
            : PasswordVerificationResult.Success;
    }

    private static byte[] Compute(string password, byte[] salt, int memoryKib, int iterations, int parallelism, int hashSize)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memoryKib,
            Iterations = iterations,
            DegreeOfParallelism = parallelism
        };
        return argon2.GetBytes(hashSize);
    }

    private static string Encode(int m, int t, int p, byte[] salt, byte[] hash) =>
        $"$argon2id$v=19$m={m},t={t},p={p}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

    private static bool TryDecode(
        string encoded, out int m, out int t, out int p, out byte[] salt, out byte[] hash)
    {
        m = t = p = 0;
        salt = hash = Array.Empty<byte>();

        // $argon2id$v=19$m=..,t=..,p=..$<saltB64>$<hashB64>
        var parts = encoded.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || parts[0] != "argon2id")
            return false;

        foreach (var kv in parts[2].Split(','))
        {
            var pair = kv.Split('=');
            if (pair.Length != 2 || !int.TryParse(pair[1], out var value))
                return false;

            switch (pair[0])
            {
                case "m": m = value; break;
                case "t": t = value; break;
                case "p": p = value; break;
            }
        }

        try
        {
            salt = Convert.FromBase64String(parts[3]);
            hash = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            return false;
        }

        return m > 0 && t > 0 && p > 0 && salt.Length > 0 && hash.Length > 0;
    }
}
