using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.UnitTests.AI.Workspace;

public class AiExecutionControlServiceTests
{
    private readonly Mock<IAiExecutionSessionRepository> _executionSessionRepoMock;
    private readonly Mock<IAiExecutionBudgetSnapshotRepository> _budgetSnapshotRepoMock;
    private readonly Mock<INavigationGuardService> _navigationGuardMock;
    private readonly Mock<ICurrentSessionService> _currentSessionMock;
    private readonly Mock<ILogger<AiExecutionControlService>> _loggerMock;
    private readonly AiExecutionControlService _service;

    public AiExecutionControlServiceTests()
    {
        _executionSessionRepoMock = new Mock<IAiExecutionSessionRepository>();
        _budgetSnapshotRepoMock = new Mock<IAiExecutionBudgetSnapshotRepository>();
        _navigationGuardMock = new Mock<INavigationGuardService>();
        _currentSessionMock = new Mock<ICurrentSessionService>();
        _loggerMock = new Mock<ILogger<AiExecutionControlService>>();

        _service = new AiExecutionControlService(
            _executionSessionRepoMock.Object,
            _budgetSnapshotRepoMock.Object,
            _navigationGuardMock.Object,
            _currentSessionMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task StartAsync_CreatesExecutionSession_ReturnsSuccess()
    {
        // Arrange
        var chatSessionId = Guid.NewGuid();
        var mode = ChatMode.GeneralAnalysis;
        var budget = AiExecutionBudget.Quick;
        var sessionId = Guid.NewGuid();

        _executionSessionRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(sessionId));

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(new AiExecutionSession
            {
                Id = sessionId,
                ChatSessionId = chatSessionId,
                Mode = mode,
                Status = AiExecutionStatus.Running,
                MaxSteps = budget.MaxSteps,
                MaxToolCalls = budget.MaxToolCalls,
                MaxTokens = budget.MaxTokens,
                StartedAt = DateTime.UtcNow
            }));

        _budgetSnapshotRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionBudgetSnapshot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        // Act
        var result = await _service.StartAsync(chatSessionId, mode, budget);

        // Assert
        Assert.True(result.IsSuccess);
        _executionSessionRepoMock.Verify(
            r => r.AddAsync(
                It.Is<AiExecutionSession>(s =>
                    s.ChatSessionId == chatSessionId &&
                    s.Mode == mode &&
                    s.Status == AiExecutionStatus.Running &&
                    s.MaxSteps == budget.MaxSteps),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StopAsync_WithRunningSession_ReturnsSuccess()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Running,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        _executionSessionRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiExecutionSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _budgetSnapshotRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionBudgetSnapshot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        // Act
        var result = await _service.StopAsync(sessionId);

        // Assert
        Assert.True(result.IsSuccess);
        _executionSessionRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiExecutionSession>(s => s.Status == AiExecutionStatus.StoppedByUser),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StopAsync_WithIdleSession_ReturnsFailure()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Idle,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        // Act
        var result = await _service.StopAsync(sessionId);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("execution_session_invalid_state", result.ErrorCode);
    }

    [Fact]
    public async Task RecordStepAsync_WithRunningSession_UpdatesCounters()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Running,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            MaxSteps = 10,
            MaxToolCalls = 50,
            MaxTokens = 8000,
            StepsExecuted = 0,
            ToolCallsExecuted = 0,
            TokensUsed = 0
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        _executionSessionRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiExecutionSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _budgetSnapshotRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionBudgetSnapshot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        // Act
        var result = await _service.RecordStepAsync(sessionId, 500);

        // Assert
        Assert.True(result.IsSuccess);
        _executionSessionRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiExecutionSession>(s =>
                    s.StepsExecuted == 1 &&
                    s.TokensUsed == 500),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RecordStepAsync_WhenBudgetExhausted_ChangesStatusToBudgetExhausted()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Running,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            MaxSteps = 1,
            MaxToolCalls = 50,
            MaxTokens = 8000,
            StepsExecuted = 0,
            ToolCallsExecuted = 0,
            TokensUsed = 0
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        _executionSessionRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiExecutionSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _budgetSnapshotRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionBudgetSnapshot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        // Act
        var result = await _service.RecordStepAsync(sessionId, 100);

        // Assert
        Assert.True(result.IsSuccess);
        _executionSessionRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiExecutionSession>(s =>
                    s.Status == AiExecutionStatus.BudgetExhausted &&
                    s.StepsExecuted == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelAsync_WithRunningSession_ReturnsSuccess()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Running,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        _executionSessionRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiExecutionSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _budgetSnapshotRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionBudgetSnapshot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        // Act
        var result = await _service.CancelAsync(sessionId);

        // Assert
        Assert.True(result.IsSuccess);
        _executionSessionRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiExecutionSession>(s => s.Status == AiExecutionStatus.Cancelled),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RetryAsync_WithFailedSession_CreatesNewSession()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var newSessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Failed,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            MaxSteps = 10,
            MaxToolCalls = 50,
            MaxDurationSeconds = 300,
            MaxTokens = 8000,
            StartedAt = DateTime.UtcNow.AddMinutes(-5)
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        _executionSessionRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(newSessionId));

        _budgetSnapshotRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiExecutionBudgetSnapshot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        // Act
        var result = await _service.RetryAsync(sessionId);

        // Assert
        Assert.True(result.IsSuccess);
        _executionSessionRepoMock.Verify(
            r => r.AddAsync(
                It.Is<AiExecutionSession>(s =>
                    s.ChatSessionId == session.ChatSessionId &&
                    s.Mode == session.Mode &&
                    s.Status == AiExecutionStatus.Running &&
                    s.MaxSteps == session.MaxSteps),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IsBudgetExhaustedAsync_WhenStepsExceeded_ReturnsTrue()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Running,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            MaxSteps = 5,
            MaxToolCalls = 50,
            MaxTokens = 8000,
            StepsExecuted = 5,
            ToolCallsExecuted = 10,
            TokensUsed = 2000
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        // Act
        var result = await _service.IsBudgetExhaustedAsync(sessionId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
    }

    [Fact]
    public async Task IsBudgetExhaustedAsync_WhenBudgetAvailable_ReturnsFalse()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var session = new AiExecutionSession
        {
            Id = sessionId,
            Status = AiExecutionStatus.Running,
            ChatSessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            MaxSteps = 10,
            MaxToolCalls = 50,
            MaxTokens = 8000,
            StepsExecuted = 2,
            ToolCallsExecuted = 5,
            TokensUsed = 1000
        };

        _executionSessionRepoMock
            .Setup(r => r.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiExecutionSession?>.Success(session));

        // Act
        var result = await _service.IsBudgetExhaustedAsync(sessionId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value);
    }
}
