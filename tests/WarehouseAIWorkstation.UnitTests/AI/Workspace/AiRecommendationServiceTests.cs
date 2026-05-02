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

public class AiRecommendationServiceTests
{
    private readonly Mock<IAiRecommendationRepository> _recommendationRepoMock;
    private readonly Mock<IAiEvidenceRepository> _evidenceRepoMock;
    private readonly Mock<IAiRequestDraftRepository> _draftRepoMock;
    private readonly Mock<ILogger<AiRecommendationService>> _loggerMock;
    private readonly AiRecommendationService _service;

    public AiRecommendationServiceTests()
    {
        _recommendationRepoMock = new Mock<IAiRecommendationRepository>();
        _evidenceRepoMock = new Mock<IAiEvidenceRepository>();
        _draftRepoMock = new Mock<IAiRequestDraftRepository>();
        _loggerMock = new Mock<ILogger<AiRecommendationService>>();

        _service = new AiRecommendationService(
            _recommendationRepoMock.Object,
            _evidenceRepoMock.Object,
            _draftRepoMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidRecommendation_ReturnsSuccess()
    {
        // Arrange
        var recommendation = new AiRecommendation
        {
            SessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            ProblemType = "Data Quality",
            Title = "Test Recommendation",
            Summary = "Test summary",
            Reason = "Test reason",
            Confidence = "high"
        };

        _recommendationRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiRecommendation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(recommendation.Id));

        // Act
        var result = await _service.CreateAsync(recommendation);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(recommendation.Id, result.Value);
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidUpdate_ReturnsSuccess()
    {
        // Arrange
        var recId = Guid.NewGuid();
        var recommendation = new AiRecommendation
        {
            Id = recId,
            SessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            Status = AiRecommendationStatus.New,
            Title = "Test Recommendation"
        };

        _recommendationRepoMock
            .Setup(r => r.GetByIdAsync(recId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRecommendation?>.Success(recommendation));

        _recommendationRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiRecommendation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        // Act
        var result = await _service.UpdateStatusAsync(recId, AiRecommendationStatus.Reviewed);

        // Assert
        Assert.True(result.IsSuccess);
        _recommendationRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiRecommendation>(rec => rec.Status == AiRecommendationStatus.Reviewed),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConvertToDraftAsync_WithValidRecommendation_CreatesDraft()
    {
        // Arrange
        var recId = Guid.NewGuid();
        var recommendation = new AiRecommendation
        {
            Id = recId,
            SessionId = Guid.NewGuid(),
            Mode = ChatMode.DirectoryAudit,
            Status = AiRecommendationStatus.Accepted,
            ProblemType = "Data Quality",
            Title = "Test Recommendation",
            Summary = "Test summary",
            Reason = "Test reason",
            SuggestedNextStep = "Fix the data",
            Confidence = "high"
        };

        _recommendationRepoMock
            .Setup(r => r.GetByIdAsync(recId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRecommendation?>.Success(recommendation));

        _evidenceRepoMock
            .Setup(r => r.GetByRecommendationIdAsync(recId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<AiEvidence>>.Success(new List<AiEvidence>()));

        _draftRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AiRequestDraft>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.NewGuid()));

        _recommendationRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiRecommendation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        // Act
        var result = await _service.ConvertToDraftAsync(recId);

        // Assert
        Assert.True(result.IsSuccess);
        _draftRepoMock.Verify(
            r => r.AddAsync(
                It.Is<AiRequestDraft>(d =>
                    d.SessionId == recommendation.SessionId &&
                    d.Mode == recommendation.Mode &&
                    d.Title == recommendation.Title &&
                    d.RecommendationIds.Contains(recId)),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _recommendationRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiRecommendation>(rec => rec.Status == AiRecommendationStatus.Drafted),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConvertToDraftAsync_WithRejectedRecommendation_ReturnsFailure()
    {
        // Arrange
        var recId = Guid.NewGuid();
        var recommendation = new AiRecommendation
        {
            Id = recId,
            SessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            Status = AiRecommendationStatus.Rejected,
            Title = "Test Recommendation"
        };

        _recommendationRepoMock
            .Setup(r => r.GetByIdAsync(recId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRecommendation?>.Success(recommendation));

        // Act
        var result = await _service.ConvertToDraftAsync(recId);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("recommendation_invalid_state", result.ErrorCode);
    }

    [Fact]
    public async Task LinkEvidenceAsync_ValidIds_LinksEvidence()
    {
        // Arrange
        var recId = Guid.NewGuid();
        var evidenceId = Guid.NewGuid();

        var recommendation = new AiRecommendation
        {
            Id = recId,
            SessionId = Guid.NewGuid(),
            Mode = ChatMode.GeneralAnalysis,
            Status = AiRecommendationStatus.New,
            Title = "Test Recommendation",
            EvidenceIds = Array.Empty<Guid>()
        };

        var evidence = new AiEvidence
        {
            Id = evidenceId,
            SessionId = Guid.NewGuid(),
            SourceType = "text_snippet",
            SourceReference = "test",
            Title = "Test Evidence",
            Content = "Test content",
            Reason = "Test reason"
        };

        _recommendationRepoMock
            .Setup(r => r.GetByIdAsync(recId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiRecommendation?>.Success(recommendation));

        _evidenceRepoMock
            .Setup(r => r.GetByIdAsync(evidenceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<AiEvidence?>.Success(evidence));

        _recommendationRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiRecommendation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        _evidenceRepoMock
            .Setup(r => r.UpdateAsync(It.IsAny<AiEvidence>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        // Act
        var result = await _service.LinkEvidenceAsync(recId, evidenceId);

        // Assert
        Assert.True(result.IsSuccess);
        _recommendationRepoMock.Verify(
            r => r.UpdateAsync(
                It.Is<AiRecommendation>(rec => rec.EvidenceIds.Contains(evidenceId)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
