using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.Services;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Browser;

/// <summary>The mail page: folders on the left, message list or the open message on the right.</summary>
public sealed class EmailViewModel : ViewModelBase, IBrowserPage, IDisposable
{
    // One screen of the mail page: which folder is shown and which mail is open (if any)
    private sealed record EmailState(EmailFolderViewModel? Folder, EmailMessage? Message);

    private readonly NoteService _note;
    private readonly MailboxService _mailbox;
    private readonly EmailMessage _dailyObjective;
    private readonly Dictionary<string, EmailMessage> _mapped = new();
    private readonly Stack<EmailState> _back = new();
    private EmailFolderViewModel? _selectedFolder;
    private EmailMessage? _openMessage;
    private string _statusText = "";

    public EmailViewModel(NoteService note, MailboxService mailbox)
    {
        _note = note;
        _mailbox = mailbox;

        // The daily objective mail stays pinned at the top of the Inbox. The other mails arrive every shift.
        _dailyObjective = new EmailMessage(
                "Inbox",
                "Mane-san",
                "mane@ingatmail.com",
                "Daily Objective",
                "08:00",
                new[]
                {
                    "Good morning! Here is what needs your attention on today's shift.",
                    "When you are ready, copy the list to your note so you can keep it in view while you work."
                },
                new[]
                {
                    "Placeholder task 1",
                    "Placeholder task 2",
                    "Placeholder task 3"
                });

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

        _mailbox.Changed += OnMailArrived;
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

    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }

    public bool IsReading => OpenMessage is not null;
    public bool IsListVisible => OpenMessage is null;
    public bool IsFolderEmpty => Messages.Count == 0;
    public string EmptyText => $"No messages in {SelectedFolder?.Name ?? "this folder"}.";

    public ICommand OpenMessageCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand CopyObjectivesCommand { get; }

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

    private void Open(EmailMessage message) => NavigateTo(SelectedFolder, message);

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

        if (SelectedFolder.Name == "Inbox") Messages.Add(_dailyObjective);
        foreach (var mail in _mailbox.GetMessages(SelectedFolder.Name))
            Messages.Add(ToMessage(mail));
    }

    // Keeps one EmailMessage per mail, so an open mail stays the same object when the list reloads
    private EmailMessage ToMessage(MailDto mail)
    {
        if (!_mapped.TryGetValue(mail.Id, out var message))
        {
            message = new EmailMessage(mail.Folder, mail.Sender, mail.SenderAddress, mail.Subject, mail.SentText,
                mail.Body, Array.Empty<string>(), mail.Attachment);
            _mapped[mail.Id] = message;
        }
        return message;
    }

    // New mails arrived (a new shift started) or a new run began: the folder list is rebuilt
    private void OnMailArrived()
    {
        _mapped.Clear();
        LoadMessages();
        NotifyViewState();
    }

    public void Dispose() => _mailbox.Changed -= OnMailArrived;

    // Puts the open mail's objectives on the sticky note
    private void CopyObjectives()
    {
        if (OpenMessage is null || !OpenMessage.HasObjectives) return;

        _note.SetObjectives(OpenMessage.NumberedObjectives);
        StatusText = "Copied to your note.";
    }

    private void NotifyViewState()
    {
        OnPropertyChanged(nameof(IsReading));
        OnPropertyChanged(nameof(IsListVisible));
        OnPropertyChanged(nameof(IsFolderEmpty));
        OnPropertyChanged(nameof(EmptyText));
    }
}