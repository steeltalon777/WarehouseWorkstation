using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class AuthContextRefreshServiceTests
{
    [Fact]
    public async Task RefreshAsync_ReturnsDeniedTokenStatus_WhenServerRejectsToken()
    {
        var service = new AuthContextRefreshService(
            new StubAuthContextClient(Result<AuthContextResponse>.Failure("unauthorized", "sync_unauthorized")),
            NullLogger<AuthContextRefreshService>.Instance);

        var result = await service.RefreshAsync("https://sync.example", "token");

        Assert.False(result.IsSuccess);
        Assert.Equal(TokenStatus.Denied, result.TokenStatus);
    }

    [Fact]
    public async Task RefreshAsync_ReturnsInvalidTokenStatus_WhenTokenIsInvalid()
    {
        var service = new AuthContextRefreshService(
            new StubAuthContextClient(Result<AuthContextResponse>.Failure("invalid token", "sync_invalid_token")),
            NullLogger<AuthContextRefreshService>.Instance);

        var result = await service.RefreshAsync("https://sync.example", "token");

        Assert.False(result.IsSuccess);
        Assert.Equal(TokenStatus.Invalid, result.TokenStatus);
    }

    private sealed class StubAuthContextClient : IAuthContextClient
    {
        private readonly Result<AuthContextResponse> _result;

        public StubAuthContextClient(Result<AuthContextResponse> result)
        {
            _result = result;
        }

        public Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default)
            => Task.FromResult(_result);
    }
}
