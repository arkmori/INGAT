using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Threading;

using Ingat.App.ViewModels.Game;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.App.ViewModels.Tutorial;

namespace Ingat.App.ViewModels.Browser;

/// <summary>The fake browser: a tab strip, back and refresh buttons, an address bar and the active tab's page.</summary>
public sealed class BrowserViewModel : ViewModelBase, IDisposable
{
    public const string SystemKey = "system";
    public const string EmailsKey = "emails";
    public const string DownloadSiteKey = "download-site";
    private const string SystemUrl = "https://ingat.system.com";
    private const string PhishingSystemUrl = "https://ingatt.system.com";

    private enum StepKind { Page, TabSwitch }

    // Page: the tab moved to a new screen. TabSwitch: the player left this tab for another one.
    private sealed record HistoryStep(StepKind Kind, BrowserTabViewModel Tab);

    private readonly List<HistoryStep> _history = new();
    private readonly RelayCommand _backCommand;
    private readonly RelayCommand _refreshCommand;
    private readonly GameViewModel? _gamePage;
    private readonly BrowserTabViewModel _systemTab;
    private readonly BrowserTabViewModel _emailTab;
    private readonly ITutorialEvents _tutorial;
    private BrowserTabViewModel? _activeTab;
    private bool _isUpdatePromptVisible;
    private bool _isFakeUpdateSiteVisible;
    private string? _lastDownloadChoice;
    private string _threatFeedbackText = "";
    private DispatcherTimer? _threatFeedbackTimer;

    public BrowserViewModel(ViewModelBase systemPage, ViewModelBase emailPage, bool showUpdatePrompt = false,
        ITutorialEvents? tutorial = null)
    {
        _tutorial = tutorial ?? NullTutorialEvents.Instance;
        Tabs = new ObservableCollection<BrowserTabViewModel>();
        _backCommand = new RelayCommand(_ => GoBack(), _ => CanGoBack);
        _refreshCommand = new RelayCommand(_ => Refresh(), _ => CanRefresh);
        AcceptUpdateCommand = new RelayCommand(AcceptUpdate);
        DismissUpdateCommand = new RelayCommand(DismissUpdate);
        ReturnFromFakeSiteCommand = new RelayCommand(ReturnFromFakeSite);
        DownloadButtons = new[]
        {
            "Download update", "Download now", "Install update", "Quick install",
            "Secure download", "Download manager", "Mirror 1", "Mirror 2"
        }.Select(text => new ChoiceViewModel(text, new RelayCommand(() => SelectDownload(text)))).ToList();

        _gamePage = systemPage as GameViewModel;
        _systemTab = AddTab(SystemKey, "INGAT", SystemUrl, systemPage, false);
        _emailTab = AddTab(EmailsKey, "Emails", "https://ingatmail.com", emailPage, false);
        // Mail is available from the browser even before the player signs in to INGAT.
        _emailTab.IsEnabled = true;
        Activate(_systemTab, recordHistory: false);
        if (_gamePage is not null)
        {
            _gamePage.LoginPhishingDomainEventChanged += OnLoginPhishingDomainEventChanged;
            _gamePage.AuthenticationStateChanged += OnAuthenticationStateChanged;
        }
        if (showUpdatePrompt)
        {
            IsUpdatePromptVisible = true;
            _tutorial.Report(TutorialEvent.UpdatePromptShown);
        }
    }

    // Called when the browser window closes: every page stops listening to the run and the mailbox
    public void Dispose()
    {
        _threatFeedbackTimer?.Stop();
        if (_gamePage is not null)
        {
            _gamePage.LoginPhishingDomainEventChanged -= OnLoginPhishingDomainEventChanged;
            _gamePage.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        }

        if (IsUpdatePromptVisible)
        {
            _gamePage?.RecordThreatEvent("Fake download", false);
            _tutorial.Report(TutorialEvent.UpdatePromptDismissed);
        }
        else if (IsFakeUpdateSiteVisible)
        {
            _gamePage?.RecordThreatEvent("Fake download", false);
            _tutorial.Report(TutorialEvent.UpdateSiteClosed);
        }

        foreach (var tab in Tabs) (tab.Content as IDisposable)?.Dispose();
    }

    public ObservableCollection<BrowserTabViewModel> Tabs { get; }

    public BrowserTabViewModel? ActiveTab
    {
        get => _activeTab;
        private set
        {
            if (!SetProperty(ref _activeTab, value)) return;
            OnPropertyChanged(nameof(AddressText));
            OnPropertyChanged(nameof(IsDownloadSiteActive));
            OnPropertyChanged(nameof(ShowUpdatePrompt));
            OnPropertyChanged(nameof(ShowFakeUpdateSite));
            OnPropertyChanged(nameof(IsBrowserPageVisible));
        }
    }

    public string AddressText => ShowFakeUpdateSite
        ? "https://ingatt-browser-update.example"
        : ActiveTab?.Url ?? "";

    // The update prompt and the fake update site cover the page area, except while the Mega Byte Warehouse tab is in front
    public bool IsDownloadSiteActive => ActiveTab?.Key == DownloadSiteKey;
    public bool ShowUpdatePrompt => IsUpdatePromptVisible && !IsDownloadSiteActive;
    public bool ShowFakeUpdateSite => IsFakeUpdateSiteVisible && !IsDownloadSiteActive;

    public bool IsUpdatePromptVisible
    {
        get => _isUpdatePromptVisible;
        private set
        {
            if (!SetProperty(ref _isUpdatePromptVisible, value)) return;
            OnPropertyChanged(nameof(ShowUpdatePrompt));
            OnPropertyChanged(nameof(IsBrowserPageVisible));
        }
    }

    public bool IsFakeUpdateSiteVisible
    {
        get => _isFakeUpdateSiteVisible;
        private set
        {
            if (!SetProperty(ref _isFakeUpdateSiteVisible, value)) return;
            OnPropertyChanged(nameof(ShowFakeUpdateSite));
            OnPropertyChanged(nameof(IsBrowserPageVisible));
            OnPropertyChanged(nameof(AddressText));
        }
    }

    public bool IsBrowserPageVisible => !ShowUpdatePrompt && !ShowFakeUpdateSite;
    public string? LastDownloadChoice
    {
        get => _lastDownloadChoice;
        private set => SetProperty(ref _lastDownloadChoice, value);
    }

    public string ThreatFeedbackText
    {
        get => _threatFeedbackText;
        private set
        {
            if (!SetProperty(ref _threatFeedbackText, value)) return;
            OnPropertyChanged(nameof(HasThreatFeedback));
        }
    }

    public bool HasThreatFeedback => ThreatFeedbackText.Length > 0;

    public IReadOnlyList<ChoiceViewModel> DownloadButtons { get; }
    public ICommand AcceptUpdateCommand { get; }
    public ICommand DismissUpdateCommand { get; }
    public ICommand ReturnFromFakeSiteCommand { get; }

    public bool IsLoginPhishingDomainEventActive =>
        ActiveTab?.Key == SystemKey && _gamePage?.IsLoginPhishingEventActive == true;

    // Back is locked while the player is on their first view
    public bool CanGoBack => _history.Count > 0;

    // Refresh is locked on tabs that have nothing to reset
    public bool CanRefresh => ActiveTab?.Content is IRefreshable;

    public ICommand BackCommand => _backCommand;
    public ICommand RefreshCommand => _refreshCommand;

    public async Task<bool> CompleteLoginPhishingDomainEventAsync()
    {
        if (!IsLoginPhishingDomainEventActive || _gamePage is null) return false;
        bool completed = await _gamePage.CompleteLoginPhishingTutorialAsync();
        if (completed)
        {
            ShowThreatFeedback("Phishing address caught. The INGAT address is restored.");
            _tutorial.Report(TutorialEvent.PhishingDomainRestored);
        }
        return completed;
    }

    private BrowserTabViewModel AddTab(string key, string title, string url, ViewModelBase content, bool canClose)
    {
        var tab = new BrowserTabViewModel(key, title, url, content, canClose, SelectTab, CloseTab);
        Tabs.Add(tab);

        // Pages with their own screens tell the browser when they move or reset
        if (content is IBrowserPage page)
            page.Navigated += kind => OnPageNavigated(tab, kind);

        return tab;
    }

    private void OnPageNavigated(BrowserTabViewModel tab, PageNavigationKind kind)
    {
        if (kind == PageNavigationKind.Reset)
            _history.RemoveAll(s => s.Kind == StepKind.Page && ReferenceEquals(s.Tab, tab));
        else
            _history.Add(new HistoryStep(StepKind.Page, tab));

        UpdateNavigationState();
    }

    private void OnLoginPhishingDomainEventChanged(bool isActive)
    {
        _systemTab.Url = isActive ? PhishingSystemUrl : SystemUrl;
        OnPropertyChanged(nameof(AddressText));
        OnPropertyChanged(nameof(IsLoginPhishingDomainEventActive));
    }

    private void OnAuthenticationStateChanged(bool isLoggedIn)
    {
        _emailTab.IsEnabled = isLoggedIn;
        if (isLoggedIn) return;

        _history.RemoveAll(step => ReferenceEquals(step.Tab, _emailTab));
        if (ReferenceEquals(ActiveTab, _emailTab)) Activate(_systemTab, recordHistory: false);
        UpdateNavigationState();
    }

    // Called when the player clicks a tab
    private void SelectTab(BrowserTabViewModel tab)
    {
        Activate(tab, recordHistory: true);
        if (tab.Key == EmailsKey) _tutorial.Report(TutorialEvent.EmailTabOpened);
    }

    private void AcceptUpdate()
    {
        ShowThreatFeedback("");
        IsUpdatePromptVisible = false;
        IsFakeUpdateSiteVisible = true;
    }

    private void DismissUpdate()
    {
        IsUpdatePromptVisible = false;
        _gamePage?.RecordThreatEvent("Fake download", false);
        ShowThreatFeedback("Fake update avoided. You kept the browser safe.");
        _tutorial.Report(TutorialEvent.UpdatePromptDismissed);
    }

    // Any download button on the fake update site opens the Mega Byte Warehouse tab
    private void SelectDownload(string text)
    {
        LastDownloadChoice = text;
        _gamePage?.RecordThreatEvent("Fake download", true);
        OpenDownloadSite();
        _tutorial.Report(TutorialEvent.UpdateDownloadClicked);
    }

    private void OpenDownloadSite()
    {
        var existing = Tabs.FirstOrDefault(t => t.Key == DownloadSiteKey);
        if (existing is not null)
        {
            Activate(existing, recordHistory: true);
            return;
        }

        var site = new FakeDownloadSiteViewModel(OnAdButtonClicked, OnRealDownloadClicked);
        var tab = AddTab(DownloadSiteKey, FakeDownloadSiteViewModel.Title, FakeDownloadSiteViewModel.Url, site, canClose: true);
        Activate(tab, recordHistory: true);
    }

    // A decoy on the download site: Mane-san steps in (during the tutorial) and the browser says it was bait
    private void OnAdButtonClicked(string button)
    {
        ShowThreatFeedback($"\"{button}\" was bait, not the real download. Look for the genuine button before you click.");
        _tutorial.Report(TutorialEvent.AdSiteWrongButton);
    }

    // The genuine button in the middle. Nothing is downloaded: the tab closes and the player is back on the update site
    private void OnRealDownloadClicked()
    {
        var tab = Tabs.FirstOrDefault(t => t.Key == DownloadSiteKey);
        if (tab is not null) CloseTab(tab);
        ShowThreatFeedback("That was the real download button, but nothing should be downloaded from here. Return to INGAT.");
        _tutorial.Report(TutorialEvent.AdSiteRealButton);
    }

    private void ShowThreatFeedback(string message)
    {
        _threatFeedbackTimer?.Stop();
        ThreatFeedbackText = message;
        if (message.Length == 0) return;

        try
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (!ReferenceEquals(_threatFeedbackTimer, timer)) return;
                _threatFeedbackTimer = null;
                ThreatFeedbackText = "";
            };
            _threatFeedbackTimer = timer;
            timer.Start();
        }
        catch (InvalidOperationException)
        {
            // No UI loop (unit tests): the message simply stays until the next one replaces it
        }
    }

    private void ReturnFromFakeSite()
    {
        IsFakeUpdateSiteVisible = false;
        LastDownloadChoice = null;
        _gamePage?.RecordThreatEvent("Fake download", false);
        _tutorial.Report(TutorialEvent.UpdateSiteClosed);
    }

    private void Activate(BrowserTabViewModel tab, bool recordHistory)
    {
        if (!tab.IsEnabled) return;
        var previous = ActiveTab;
        if (recordHistory && previous is not null && !ReferenceEquals(previous, tab))
            _history.Add(new HistoryStep(StepKind.TabSwitch, previous));

        foreach (var t in Tabs) t.IsActive = ReferenceEquals(t, tab);
        ActiveTab = tab;
        UpdateNavigationState();
    }

    // Sends the player back to the last place they were: a previous screen or a previous tab
    private void GoBack()
    {
        while (_history.Count > 0)
        {
            var step = _history[^1];
            _history.RemoveAt(_history.Count - 1);

            // Skip steps that belong to a tab that no longer exists
            if (!Tabs.Contains(step.Tab)) continue;

            if (step.Kind == StepKind.TabSwitch)
            {
                if (ReferenceEquals(step.Tab, ActiveTab)) continue;
                Activate(step.Tab, recordHistory: false);
                break;
            }

            // A screen step in another tab: bring that tab to the front first
            if (!ReferenceEquals(step.Tab, ActiveTab))
            {
                _history.Add(step);
                Activate(step.Tab, recordHistory: false);
                break;
            }

            (step.Tab.Content as IBrowserPage)?.GoBack();
            break;
        }

        UpdateNavigationState();
    }

    // Resets the current screen of the active tab. The player stays logged in.
    private void Refresh()
    {
        (ActiveTab?.Content as IRefreshable)?.Refresh();
        UpdateNavigationState();
    }

    private void CloseTab(BrowserTabViewModel tab)
    {
        if (!tab.CanClose) return;

        int index = Tabs.IndexOf(tab);
        if (index < 0) return;

        bool wasActive = ReferenceEquals(tab, ActiveTab);
        Tabs.Remove(tab);
        (tab.Content as IDisposable)?.Dispose();
        _history.RemoveAll(s => ReferenceEquals(s.Tab, tab));

        // If the closed tab was in front, return to the tab the player came from, or its neighbour
        if (wasActive && Tabs.Count > 0)
            Activate(TakePreviousTab() ?? Tabs[Math.Min(index, Tabs.Count - 1)], recordHistory: false);
        else
            UpdateNavigationState();
    }

    // Removes and returns the most recent tab the player switched away from
    private BrowserTabViewModel? TakePreviousTab()
    {
        for (int i = _history.Count - 1; i >= 0; i--)
        {
            if (_history[i].Kind != StepKind.TabSwitch) continue;

            var tab = _history[i].Tab;
            _history.RemoveAt(i);
            return tab;
        }

        return null;
    }

    private void UpdateNavigationState()
    {
        _backCommand.RaiseCanExecuteChanged();
        _refreshCommand.RaiseCanExecuteChanged();
    }
}
