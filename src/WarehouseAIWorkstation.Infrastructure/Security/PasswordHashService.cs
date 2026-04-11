using System.Security.Cryptography;
using System.Text;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Security;

/// <summary>
/// PBKDF2-based password hashing service.
/// Format: {algorithm}:{iterations}:{saltBase64}:{hashBase64}
/// Current algorithm: PBKDF2-HMAC-SHA256
/// </summary>
public sealed class PasswordHashService : IPasswordHashService
{
    private const string AlgorithmName = "PBKDF2-HMAC-SHA256";
    private const int DefaultIterations = 100_000;
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;

    public Result<string> Hash(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return Result<string>.Failure("Password cannot be empty.", "password_empty");
        }

        try
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[SaltSizeBytes];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(
                Encoding.UTF8.GetBytes(password),
                salt,
                DefaultIterations,
                HashAlgorithmName.SHA256);

            var hash = pbkdf2.GetBytes(HashSizeBytes);

            // Format: algorithm:iterations:salt:hash
            var result = $"{AlgorithmName}:{DefaultIterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
            return Result<string>.Success(result);
        }
        catch (Exception ex)
        {
            return Result<string>.Failure($"Password hashing failed: {ex.Message}", "password_hash_error");
        }
    }

    public Result<bool> Verify(string password, string hash)
    {
        if (string.IsNullOrEmpty(password))
        {
            return Result<bool>.Failure("Password cannot be empty.", "password_empty");
        }

        if (string.IsNullOrEmpty(hash))
        {
            return Result<bool>.Failure("Hash cannot be empty.", "hash_empty");
        }

        try
        {
            var parts = hash.Split(':');
            if (parts.Length != 4)
            {
                return Result<bool>.Failure("Invalid hash format.", "hash_invalid_format");
            }

            var algorithm = parts[0];
            if (!int.TryParse(parts[1], out var iterations))
            {
                return Result<bool>.Failure("Invalid iterations value.", "hash_invalid_iterations");
            }

            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);

            if (algorithm != AlgorithmName)
            {
                return Result<bool>.Failure($"Unsupported algorithm: {algorithm}", "hash_unsupported_algorithm");
            }

            using var pbkdf2 = new Rfc2898DeriveBytes(
                Encoding.UTF8.GetBytes(password),
                salt,
                iterations,
                HashAlgorithmName.SHA256);

            var actualHash = pbkdf2.GetBytes(HashSizeBytes);

            return Result<bool>.Success(CryptographicOperations.FixedTimeEquals(actualHash, expectedHash));
        }
        catch (FormatException)
        {
            return Result<bool>.Failure("Invalid hash encoding.", "hash_invalid_encoding");
        }
        catch (Exception ex)
        {
            return Result<bool>.Failure($"Password verification failed: {ex.Message}", "password_verify_error");
        }
    }

    public bool NeedsMigration(string hash)
    {
        if (string.IsNullOrEmpty(hash))
        {
            return true;
        }

        var parts = hash.Split(':');
        if (parts.Length != 4)
        {
            return true;
        }

        if (parts[0] != AlgorithmName)
        {
            return true;
        }

        if (!int.TryParse(parts[1], out var iterations))
        {
            return true;
        }

        // Migrate if iterations are below current default
        return iterations < DefaultIterations;
    }
}
