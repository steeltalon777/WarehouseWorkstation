using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.ViewModels.Chat;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Attachments;

public sealed partial class AttachmentPageViewModel : PageViewModelBase
{
    private readonly IChatSessionStore _chatSessionStore;
    private readonly IAttachmentIntakeRouter _attachmentIntakeRouter;
    private readonly IAttachmentSummaryService _attachmentSummaryService;
    private readonly NotificationCenterViewModel _notificationCenterViewModel;
    private readonly StatusBarViewModel _statusBarViewModel;

    public AttachmentPageViewModel(
        IChatSessionStore chatSessionStore,
        IAttachmentIntakeRouter attachmentIntakeRouter,
        IAttachmentSummaryService attachmentSummaryService,
        NotificationCenterViewModel notificationCenterViewModel,
        StatusBarViewModel statusBarViewModel) : base("Вложения")
    {
        _chatSessionStore = chatSessionStore;
        _attachmentIntakeRouter = attachmentIntakeRouter;
        _attachmentSummaryService = attachmentSummaryService;
        _notificationCenterViewModel = notificationCenterViewModel;
        _statusBarViewModel = statusBarViewModel;

        Attachments = new ObservableCollection<ChatAttachmentViewModel>();
        _ = ReloadAsync();
    }

    public ObservableCollection<ChatAttachmentViewModel> Attachments { get; }

    public string PendingFilePath { get; set; } = string.Empty;

    public string PendingMimeType { get; set; } = string.Empty;

    private ChatAttachmentViewModel? _selectedAttachment;
    public ChatAttachmentViewModel? SelectedAttachment
    {
        get => _selectedAttachment;
        set
        {
            if (SetProperty(ref _selectedAttachment, value))
            {
                UpdateSelectionDetails();
            }
        }
    }

    public string IntakeModeDisplay { get; private set; } = "-";

    public string ProcessingStatusDisplay { get; private set; } = "-";

    public string ExtractedSummary { get; private set; } = "-";

    public bool IsSupported { get; private set; }

    public string SupportBadge { get; private set; } = "-";

    [RelayCommand]
    private Task AddAttachmentAsync() => ExecuteAsync(async () =>
    {
        var session = await EnsureCurrentSessionAsync();
        var localPath = string.IsNullOrWhiteSpace(PendingFilePath) ? "sample.pdf" : PendingFilePath.Trim();
        var attachment = _attachmentIntakeRouter.BuildAttachment(
            session.Id,
            localPath,
            string.IsNullOrWhiteSpace(PendingMimeType) ? null : PendingMimeType.Trim());

        ApplySummary(attachment);
        await _chatSessionStore.AddAttachmentAsync(attachment);
        await ReloadAsync();

        SelectedAttachment = Attachments.FirstOrDefault(item => item.Attachment.Id == attachment.Id);
        PendingFilePath = string.Empty;
        PendingMimeType = string.Empty;
        OnPropertyChanged(nameof(PendingFilePath));
        OnPropertyChanged(nameof(PendingMimeType));

        _notificationCenterViewModel.Push($"Добавлено вложение: {attachment.FileName}");
    });

    [RelayCommand]
    private Task RemoveAttachmentAsync() => ExecuteAsync(async () =>
    {
        if (SelectedAttachment is null)
        {
            return;
        }

        await _chatSessionStore.RemoveAttachmentAsync(SelectedAttachment.Attachment.Id);
        await ReloadAsync();
        SelectedAttachment = Attachments.FirstOrDefault();
        _notificationCenterViewModel.Push("Вложение удалено");
    });

    [RelayCommand]
    private Task ClassifyAttachmentAsync() => ExecuteAsync(async () =>
    {
        if (SelectedAttachment is null)
        {
            return;
        }

        var localPath = SelectedAttachment.Attachment.LocalPath;
        var mimeType = string.IsNullOrWhiteSpace(SelectedAttachment.Attachment.MimeType)
            ? null
            : SelectedAttachment.Attachment.MimeType;

        var rebuiltAttachment = _attachmentIntakeRouter.BuildAttachment(
            SelectedAttachment.Attachment.SessionId,
            localPath,
            mimeType);

        SelectedAttachment.Attachment.FileName = rebuiltAttachment.FileName;
        SelectedAttachment.Attachment.FileExtension = rebuiltAttachment.FileExtension;
        SelectedAttachment.Attachment.MimeType = rebuiltAttachment.MimeType;
        SelectedAttachment.Attachment.FileSizeBytes = rebuiltAttachment.FileSizeBytes;
        SelectedAttachment.Attachment.IntakeMode = rebuiltAttachment.IntakeMode;
        SelectedAttachment.Attachment.ProcessingStatus = rebuiltAttachment.ProcessingStatus;
        ApplySummary(SelectedAttachment.Attachment);

        SelectedAttachment.Refresh();
        UpdateSelectionDetails();
        await Task.CompletedTask;
    });

    [RelayCommand]
    private Task GenerateSummaryAsync() => ExecuteAsync(async () =>
    {
        if (SelectedAttachment is null)
        {
            return;
        }

        ApplySummary(SelectedAttachment.Attachment);
        SelectedAttachment.Refresh();
        UpdateSelectionDetails();
        await Task.CompletedTask;
    });

    [RelayCommand]
    private Task RefreshSummaryAsync() => GenerateSummaryAsync();

    private void ApplySummary(ChatAttachment attachment)
    {
        var summary = _attachmentSummaryService.BuildSummary(attachment);
        attachment.ExtractedSummary = summary.SummaryText;
        attachment.ProcessingStatus = attachment.IntakeMode == AttachmentIntakeMode.BinaryUnsupported
            ? AttachmentProcessingStatus.Unsupported
            : AttachmentProcessingStatus.Classified;
    }

    private async Task<ChatSession> EnsureCurrentSessionAsync()
    {
        var sessions = await _chatSessionStore.GetAllAsync();
        var activeSession = sessions.FirstOrDefault();
        if (activeSession is not null)
        {
            return activeSession;
        }

        var createdSession = await _chatSessionStore.CreateSessionAsync(
            new ChatSession
            {
                Id = Guid.NewGuid(),
                Title = "Сессия вложений",
                CreatedAt = DateTime.Now,
                LastActivityAt = DateTime.Now,
                Mode = ChatMode.GeneralAnalysis,
                ContextWindowTokens = 128000
            });

        return createdSession;
    }

    private async Task ReloadAsync()
    {
        var currentSession = await EnsureCurrentSessionAsync();
        var attachments = await _chatSessionStore.GetAttachmentsAsync(currentSession.Id);

        Attachments.Clear();
        foreach (var attachment in attachments.OrderByDescending(item => item.CreatedAt))
        {
            Attachments.Add(new ChatAttachmentViewModel(attachment));
        }

        if (Attachments.Count > 0)
        {
            SelectedAttachment = Attachments[0];
        }
        else
        {
            SelectedAttachment = null;
            UpdateSelectionDetails();
        }
    }

    private void UpdateSelectionDetails()
    {
        IntakeModeDisplay = SelectedAttachment?.IntakeModeDisplay ?? "-";
        ProcessingStatusDisplay = SelectedAttachment?.ProcessingStatusDisplay ?? "-";
        ExtractedSummary = SelectedAttachment?.ExtractedSummary ?? "-";
        IsSupported = SelectedAttachment?.IsSupported ?? false;
        SupportBadge = SelectedAttachment?.SupportBadge ?? "-";

        OnPropertyChanged(nameof(IntakeModeDisplay));
        OnPropertyChanged(nameof(ProcessingStatusDisplay));
        OnPropertyChanged(nameof(ExtractedSummary));
        OnPropertyChanged(nameof(IsSupported));
        OnPropertyChanged(nameof(SupportBadge));
    }

    private async Task ExecuteAsync(Func<Task> action)
    {
        try
        {
            State = PageState.Loading;
            ErrorText = string.Empty;
            await action();
            State = PageState.Data;
            _statusBarViewModel.SetFooter("Состояние вложений обновлено");
        }
        catch (Exception exception)
        {
            State = PageState.Error;
            ErrorText = exception.Message;
            _statusBarViewModel.SetFooter("Ошибка страницы вложений");
        }
    }
}
