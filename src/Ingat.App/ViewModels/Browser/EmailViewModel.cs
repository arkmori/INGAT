using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Threading;
using Ingat.App.Services;
using Ingat.App.ViewModels.Tutorial;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Browser;

/// <summary>The mail page: folders on the left, message list or the open message on the right.</summary>
public sealed class EmailViewModel : ViewModelBase, IBrowserPage, IDisposable
{
    // One screen of the mail page: which folder is shown and which mail is open (if any)
    private sealed record EmailState(EmailFolderViewModel? Folder, EmailMessage? Message);

    private readonly ISoundEffects _sfx;
    private readonly NoteService _note;
    private readonly MailboxService _mailbox;
    private readonly ShiftObjectivesService? _objectives;
    private readonly ITutorialEvents _tutorial;
    private readonly RelayCommand _markReadCommand;
    private readonly RelayCommand _reportCommand;
    private readonly RelayCommand _deleteCommand;
    private readonly RelayCommand _openLinkCommand;
    private readonly Stack<EmailState> _back = new();
    private EmailFolderViewModel? _selectedFolder;
    private EmailMessage? _openMessage;
    private string _statusText = "";
    private DispatcherTimer? _statusTimer;

    public EmailViewModel(NoteService note, MailboxService mailbox, ShiftObjectivesService? objectives = null,
        ISoundEffects? sfx = null, ITutorialEvents? tutorial = null)
    {
        _sfx = sfx ?? new NullSoundEffects();
        _note = note;
        _mailbox = mailbox;
        _objectives = objectives;
        _tutorial = tutorial ?? NullTutorialEvents.Instance;

        Messages = new ObservableCollection<EmailMessage>();
        Folders = new ObservableCollection<EmailFolderViewModel>
        {
            new EmailFolderViewModel("Inbox", SelectFolder),
            new EmailFolderViewModel("Reports", SelectFolder),
            new EmailFolderViewModel("Spam", SelectFolder)
        };

        OpenMessageCommand = new RelayCommand(parameter =>
        {
            if (parameter is EmailMessage message) Open(message);
        });
        BackCommand = new RelayCommand(CloseMessage);
        CopyObjectivesCommand = new RelayCommand(CopyObjectives);
        _markReadCommand = new RelayCommand(_ => ResolveCurrent(Ingat.Domain.Enums.MailAction.MarkRead), _ => CanResolveCurrent);
        _reportCommand = new RelayCommand(_ => ResolveCurrent(Ingat.Domain.Enums.MailAction.Report), _ => CanResolveCurrent);
        _deleteCommand = new RelayCommand(_ => ResolveCurrent(Ingat.Domain.Enums.MailAction.Delete), _ => CanResolveCurrent);
        _openLinkCommand = new RelayCommand(_ => OpenCurrentLink(), _ => CanOpenCurrentLink);

        _mailbox.Changed += OnMailArrived;
        if (_objectives is not null) _objectives.Changed += OnObjectivesChanged;
        Show(Folders[0], null);
    }

    public event Action<PageNavigationKind>? Navigated;

    public ObservableCollection<EmailFolderViewModel> Folders { get; }
    public ObservableCollection<EmailMessage> Messages { get; }

    public EmailFolderViewModel? SelectedFolder { get => _selectedFolder; private set => SetProperty(ref _selectedFolder, value); }

    public EmailMessage? OpenMessage
    {
        get => _openMessage;
        private set
        {
            if (!SetProperty(ref _openMessage, value)) return;
            StatusText = "";
            NotifyViewState();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (!SetProperty(ref _statusText, value)) return;
            OnPropertyChanged(nameof(HasStatus));
            _statusTimer?.Stop();
            _statusTimer = null;
            if (value.Length == 0) return;

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (!ReferenceEquals(_statusTimer, timer)) return;
                _statusTimer = null;
                StatusText = "";
            };
            _statusTimer = timer;
            timer.Start();
        }
    }

    public bool IsReading => OpenMessage is not null;
    public bool IsListVisible => OpenMessage is null;
    public bool IsFolderEmpty => Messages.Count == 0;
    public bool HasStatus => StatusText.Length > 0;
    public string EmptyText => $"No messages in {SelectedFolder?.Name ?? "this folder"}.";

    public ICommand OpenMessageCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand CopyObjectivesCommand { get; }
    public ICommand MarkReadCommand => _markReadCommand;
    public ICommand ReportCommand => _reportCommand;
    public ICommand DeleteCommand => _deleteCommand;
    public ICommand OpenLinkCommand => _openLinkCommand;

    private bool CanResolveCurrent => OpenMessage is { IsScorableMail: true, Action: Ingat.Domain.Enums.MailAction.None };

    private bool CanOpenCurrentLink => OpenMessage is { IsScorableMail: true, HasLink: true, Action: Ingat.Domain.Enums.MailAction.None };

    // Returns to the previous screen of this page (called by the browser's Back button)
    public void GoBack()
    {
        if (_back.Count == 0) return;

        var state = _back.Pop();
        Show(state.Folder, state.Message);
    }

    // Reloads the current screen and clears the "copied" message
    public void Refresh()
    {
        StatusText = "";
        LoadMessages();
        NotifyViewState();
    }

    private void SelectFolder(EmailFolderViewModel folder) => NavigateTo(folder, null);

    private void Open(EmailMessage message)
    {
        if (message.IsObjectivesMail)
        {
            _objectives?.MarkObjectivesEmailOpened();
            _tutorial.Report(TutorialEvent.ObjectiveMailOpened);
            NavigateTo(SelectedFolder, message);
            return;
        }

        bool autoRead = message.Id is not null &&
            message.Category is not Ingat.Domain.Enums.MailCategory.Phishing and not Ingat.Domain.Enums.MailCategory.Advertisement &&
            message.Action == Ingat.Domain.Enums.MailAction.None;

        if (autoRead) _mailbox.Resolve(message.Id!, Ingat.Domain.Enums.MailAction.MarkRead);

        var current = message.Id is null ? message : ToMessage(_mailbox.GetMessage(message.Id)!);
        NavigateTo(SelectedFolder, current);

        if (autoRead) StatusText = $"Marked as read. +{current.Points}.";
    }

    // The "Back to list" button in an open mail
    private void CloseMessage() => NavigateTo(SelectedFolder, null);

    // Moves to a new screen and remembers the old one for the browser's Back button
    private void NavigateTo(EmailFolderViewModel? folder, EmailMessage? message)
    {
        if (ReferenceEquals(folder, SelectedFolder) && Equals(message, OpenMessage)) return;

        _back.Push(new EmailState(SelectedFolder, OpenMessage));
        Show(folder, message);
        Navigated?.Invoke(PageNavigationKind.Forward);
    }

    private void Show(EmailFolderViewModel? folder, EmailMessage? message)
    {
        foreach (var f in Folders) f.IsSelected = ReferenceEquals(f, folder);
        SelectedFolder = folder;
        LoadMessages();
        OpenMessage = message;
        NotifyViewState();
    }

    private void LoadMessages()
    {
        Messages.Clear();
        if (SelectedFolder is null) return;

        if (SelectedFolder.Name == "Inbox") Messages.Add(CreateDailyObjectiveMessage());
        foreach (var mail in _mailbox.GetMessages(SelectedFolder.Name))
            Messages.Add(ToMessage(mail));
    }

    private EmailMessage ToMessage(MailDto mail)
    {
        return new EmailMessage(mail.Folder, mail.Sender, mail.SenderAddress, mail.Subject, mail.SentText,
            mail.Body, Array.Empty<string>(), mail.Attachment, mail.Id, mail.Category, mail.Action, mail.LinkClicked, mail.Points);
    }

    // New mails arrived (a new shift started) or a new run began: the folder list is rebuilt
    private void OnMailArrived()
    {
        LoadMessages();
        NotifyViewState();
    }

    public void Dispose()
    {
        _statusTimer?.Stop();
        _mailbox.Changed -= OnMailArrived;
        if (_objectives is not null) _objectives.Changed -= OnObjectivesChanged;
    }

    // Puts the open mail's objectives on the sticky note
    private void CopyObjectives()
    {
        if (OpenMessage is null || !OpenMessage.HasObjectives) return;

        _note.SetObjectives(_objectives?.ObjectiveEmailLines ?? OpenMessage.NumberedObjectives);
        StatusText = "Copied to your note.";
        _tutorial.Report(TutorialEvent.ObjectivesCopied);
    }

    private EmailMessage CreateDailyObjectiveMessage()
    {
        var objectives = _objectives?.ObjectiveEmailLines ?? new[]
        {
            "Placeholder task 1",
            "Placeholder task 2",
            "Placeholder task 3"
        };

        return new EmailMessage(
            "Inbox",
            "Mane-san",
            "mane@ingatmail.com",
            "Daily Objective",
            "08:00",
            new[]
            {
                "Good morning! Here is what needs your attention on today's shift.",
                "Review these objectives before you begin your work."
            },
            objectives,
            IsObjectivesMail: true);
    }

    private void ResolveCurrent(Ingat.Domain.Enums.MailAction action)
    {
        if (OpenMessage?.Id is not string id || !_mailbox.Resolve(id, action)) return;

        var updated = _mailbox.GetMessage(id);
        if (updated is not null) OpenMessage = ToMessage(updated);

        // The best verdict is correct (reporting phishing, or marking a harmless mail read); anything weaker is wrong
        int bestPoints = updated?.Category == Ingat.Domain.Enums.MailCategory.Phishing ? 2 : 1;
        if ((updated?.Points ?? 0) >= bestPoints) _sfx.PlayCorrect();
        else _sfx.PlayIncorrect();

        bool thwartedPhishing = updated?.Category == Ingat.Domain.Enums.MailCategory.Phishing &&
            action is Ingat.Domain.Enums.MailAction.Report or Ingat.Domain.Enums.MailAction.Delete;
        StatusText = thwartedPhishing
            ? action == Ingat.Domain.Enums.MailAction.Report
                ? $"Phishing threat thwarted. Reported for +{updated?.Points ?? 0} points."
                : $"Phishing threat thwarted by deleting it. Reporting earns more points (+{updated?.Points ?? 0})."
            : action switch
            {
                Ingat.Domain.Enums.MailAction.MarkRead => $"Marked as read. +{updated?.Points ?? 0}.",
                Ingat.Domain.Enums.MailAction.Report => $"Reported. +{updated?.Points ?? 0}.",
                Ingat.Domain.Enums.MailAction.Delete => $"Deleted. +{updated?.Points ?? 0}.",
                _ => ""
            };

        RefreshActionCommands();
    }

    private void OpenCurrentLink()
    {
        if (OpenMessage?.Id is not string id || !_mailbox.ClickLink(id)) return;

        // Opening the link of a phishing mail is a wrong choice
        if (OpenMessage.Category == Ingat.Domain.Enums.MailCategory.Phishing) _sfx.PlayIncorrect();

        var updated = _mailbox.GetMessage(id);
        if (updated is not null) OpenMessage = ToMessage(updated);
        StatusText = "Link opened in simulation. This mail still needs an action.";
        RefreshActionCommands();
    }

    private void OnObjectivesChanged()
    {
        LoadMessages();
        if (_objectives is not null)
            _note.UpdateObjectives(_objectives.ObjectiveEmailLines);
        if (OpenMessage?.IsObjectivesMail == true)
            OpenMessage = CreateDailyObjectiveMessage();
        NotifyViewState();
    }

    private void RefreshActionCommands()
    {
        _markReadCommand.RaiseCanExecuteChanged();
        _reportCommand.RaiseCanExecuteChanged();
        _deleteCommand.RaiseCanExecuteChanged();
        _openLinkCommand.RaiseCanExecuteChanged();
    }

    private void NotifyViewState()
    {
        OnPropertyChanged(nameof(IsReading));
        OnPropertyChanged(nameof(IsListVisible));
        OnPropertyChanged(nameof(IsFolderEmpty));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(HasStatus));
        RefreshActionCommands();
    }
}