using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.UnitTests.AI.Workspace;

public class AiApprovalGuardServiceTests
{
    private readonly Mock<IAiRequestDraftRepository> _draftRepoMock;
    private readonly Mock<IAiEvidenceRepository> _evidenceRepoMock;
    private readonly Mock<IAiRecommendationRepository> _recommendationRepoMock;
    private readonly Mock<IAiDiagnosticsSnapshotRepository> _diagnosticsRepoMock;
    private readonly Mock<ILogger<AiApprovalGuardService>> _loggerMock;
    private readonly AiApprovalGuardService _service;

    public AiApprovalGuardServiceTests()
    {
        _draftRepoMock = new Mock<IAiRequestDraftRepository>();
        _evidenceRepoMock = new Mock<IAiEvidenceRepository>();
        _recommendationRepoMock = new Mock<IAiRecommendationRepository>();
        _diagnosticsRepoMock = new Mock<IAiDiagnosticsSnapshotRepository>();
        _loggerMock = new Mock<ILogger<AiApprovalGuardService>>();

        _service = new AiApprovalGuardService(
            _draftRepoMock.Object,
            _evidenceRepoMock.Object,
            _recommendationRepoMock.Object,
            _diagnosticsRepoMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task CheckDraftApplyAsync_WithApprovedDraft_ReturnsAllowed()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var draft = new AiRequestDraft
        {
            Id = draftId,
            Status = AiRequestDraftStatus.Approved,
            Title = "Test Draft",
            Summary = "Test summary",
            Risks = "Low risk"
        };

        _draftRepoMock
            .Setup(r => r.GetByIdAsync(draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRequestDraft?>.Success(draft));

        // Act
        var result = await _service.CheckDraftApplyAsync(draftId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value.IsAllowed);
        Assert.Equal("Test Draft", result.Value.ActionDescription);
    }

    [Fact]
    public async Task CheckDraftApplyAsync_WithNewDraft_ReturnsNotAllowed()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var draft = new AiRequestDraft
        {
            Id = draftId,
            Status = AiRequestDraftStatus.New,
            Title = "Test Draft"
        };

        _draftRepoMock
            .Setup(r => r.GetByIdAsync(draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRequestDraft?>.Success(draft));

        // Act
        var result = await _service.CheckDraftApplyAsync(draftId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.False(result.Value.IsAllowed);
        Assert.Contains("New", result.Value.Reason);
    }

    [Fact]
    public async Task ApproveDraftAsync_WithValidDraft_ReturnsSuccess()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var draft = new AiRequestDraft
        {
            Id = draftId,
            Status = AiRequestDraftStatus.ReadyForReview,
            Title = "Test Draft"
        };

        _draftRepoMock
            .Setup(r => r.GetByIdAsync(draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRequestDraft?>.Success(draft));

        _draftRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiRequestDraft>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        // Act
        var result = await _service.ApproveDraftAsync(draftId);

        // Assert
        Assert.True(result.IsSuccess);
        _draftRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiRequestDraft>(d => d.Status == AiRequestDraftStatus.Approved),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ApproveDraftAsync_WithAppliedDraft_ReturnsFailure()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var draft = new AiRequestDraft
        {
            Id = draftId,
            Status = AiRequestDraftStatus.Applied,
            Title = "Test Draft"
        };

        _draftRepoMock
            .Setup(r => r.GetByIdAsync(draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRequestDraft?>.Success(draft));

        // Act
        var result = await _service.ApproveDraftAsync(draftId);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("draft_invalid_state", result.ErrorCode);
    }

    [Fact]
    public async Task RejectDraftAsync_WithValidDraft_ReturnsSuccess()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var draft = new AiRequestDraft
        {
            Id = draftId,
            Status = AiRequestDraftStatus.ReadyForReview,
            Title = "Test Draft"
        };

        _draftRepoMock
            .Setup(r => r.GetByIdAsync(draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRequestDraft?>.Success(draft));

        _draftRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiRequestDraft>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        // Act
        var result = await _service.RejectDraftAsync(draftId);

        // Assert
        Assert.True(result.IsSuccess);
        _draftRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiRequestDraft>(d => d.Status == AiRequestDraftStatus.Rejected),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RecordBlockedAttemptAsync_IncrementsCounter()
    {
        // Act
        await _service.RecordBlockedAttemptAsync("Test reason 1");
        await _service.RecordBlockedAttemptAsync("Test reason 2");

        var countResult = await _service.GetBlockedAttemptsCountAsync();

        // Assert
        Assert.True(countResult.IsSuccess);
        Assert.Equal(2, countResult.Value);
    }
}
