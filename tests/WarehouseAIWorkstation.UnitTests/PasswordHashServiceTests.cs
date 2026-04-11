using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Security;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class PasswordHashServiceTests
{
    private readonly PasswordHashService _service = new();

    [Fact]
    public void Hash_ReturnsValidHashFormat()
    {
        var result = _service.Hash("my-secret-password");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        var parts = result.Value!.Split(':');
        Assert.Equal(4, parts.Length);
        Assert.Equal("PBKDF2-HMAC-SHA256", parts[0]);
        Assert.Equal("100000", parts[1]);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForCorrectPassword()
    {
        var hashResult = _service.Hash("correct-password");
        Assert.True(hashResult.IsSuccess);

        var verifyResult = _service.Verify("correct-password", hashResult.Value!);

        Assert.True(verifyResult.IsSuccess);
        Assert.True(verifyResult.Value);
    }

    [Fact]
    public void Verify_ReturnsFalse_ForIncorrectPassword()
    {
        var hashResult = _service.Hash("correct-password");
        Assert.True(hashResult.IsSuccess);

        var verifyResult = _service.Verify("wrong-password", hashResult.Value!);

        Assert.True(verifyResult.IsSuccess);
        Assert.False(verifyResult.Value);
    }

    [Fact]
    public void Hash_Fails_OnEmptyPassword()
    {
        var result = _service.Hash(string.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal("password_empty", result.ErrorCode);
    }

    [Fact]
    public void NeedsMigration_ReturnsTrue_ForOldFormat()
    {
        Assert.True(_service.NeedsMigration(""));
        Assert.True(_service.NeedsMigration("invalid:format"));
        Assert.True(_service.NeedsMigration("OLD-ALGO:1000:salt:hash"));
    }

    [Fact]
    public void NeedsMigration_ReturnsFalse_ForCurrentFormat()
    {
        var hashResult = _service.Hash("test-password");
        Assert.True(hashResult.IsSuccess);
        Assert.False(_service.NeedsMigration(hashResult.Value!));
    }
}
