using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Users;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class CurrentSessionServiceTests
{
    [Fact]
    public void SetSession_RaisesSessionChangedEvent()
    {
        var service = new CurrentSessionService();
        var raised = false;
        service.SessionChanged += () => raised = true;

        service.SetSession(new LocalSession { LocalUserId = Guid.NewGuid(), DisplayName = "Test", Username = "test" });

        Assert.True(raised);
        Assert.NotNull(service.CurrentSession);
        Assert.Equal("Test", service.CurrentSession.DisplayName);
    }

    [Fact]
    public void ClearSession_SetsCurrentSessionToNull_AndRaisesEvent()
    {
        var service = new CurrentSessionService();
        service.SetSession(new LocalSession { LocalUserId = Guid.NewGuid(), DisplayName = "Test", Username = "test" });

        var raised = false;
        service.SessionChanged += () => raised = true;
        service.ClearSession();

        Assert.True(raised);
        Assert.Null(service.CurrentSession);
    }

    [Fact]
    public void UpdateSessionFromAuthContext_UpdatesSessionFields()
    {
        var service = new CurrentSessionService();
        service.SetSession(new LocalSession { LocalUserId = Guid.NewGuid(), DisplayName = "Test", Username = "test" });

        service.UpdateSessionFromAuthContext("root", true, "site-1", new[] { "site-1", "site-2" }, TokenStatus.Valid);

        var session = service.CurrentSession!;
        Assert.Equal("root", session.Role);
        Assert.True(session.IsRoot);
        Assert.Contains("site-1", session.SiteContextSummary);
        Assert.Equal(TokenStatus.Valid, session.TokenStatus);
        Assert.NotNull(session.AuthContextRefreshedAt);
    }
}
