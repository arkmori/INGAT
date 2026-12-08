using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Browser;

/// <summary>The mail page: folders on the left, message list or the open message on the right.</summary>
public sealed class EmailViewModel : ViewModelBase
{
    private readonly NoteService _note;
    private readonly List<EmailMessage> _allMessages;
    private EmailFolderViewModel? _selectedFolder;
    private EmailMessage? _openMessage;
    private string _statusText = "";

    public EmailViewModel(NoteService note)
    {
        _note = note;

        // Placeholder content until scenarios are seeded from the database
        _allMessages = new List<EmailMessage>
        {
            new EmailMessage(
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
                })
        };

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
        BackCommand = new RelayCommand(() => OpenMessage = null);
        CopyObjectivesCommand = new RelayCommand(CopyObjectives);

        SelectFolder(Folders[0]);
    }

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

    private void SelectFolder(EmailFolderViewModel folder)
    {
        foreach (var f in Folders) f.IsSelected = ReferenceEquals(f, folder);
        SelectedFolder = folder;
        OpenMessage = null;

        Messages.Clear();
        foreach (var message in _allMessages.Where(m => m.Folder == folder.Name))
            Messages.Add(message);

        NotifyViewState();
    }

    private void Open(EmailMessage message) => OpenMessage = message;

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