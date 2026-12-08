using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Ingat.App.ViewModels.Browser;

/// <summary>The fake browser: a tab strip, an address bar and the active tab's page.</summary>
public sealed class BrowserViewModel : ViewModelBase
{
    public const string SystemKey = "system";
    public const string EmailsKey = "emails";
    public const string InventoryKey = "inventory";

    private BrowserTabViewModel? _activeTab;
    private bool _isNewTabMenuOpen;

    public BrowserViewModel(ViewModelBase systemPage, ViewModelBase emailPage)
    {
        Tabs = new ObservableCollection<BrowserTabViewModel>();
        ToggleNewTabMenuCommand = new RelayCommand(() => IsNewTabMenuOpen = !IsNewTabMenuOpen);
        OpenInventoryCommand = new RelayCommand(OpenInventory);

        var system = AddTab(SystemKey, "INGAT", "https://ingat/system.com", systemPage, false);
        AddTab(EmailsKey, "Emails", "https://ingatmail.com", emailPage, false);
        SelectTab(system);
    }

    public ObservableCollection<BrowserTabViewModel> Tabs { get; }

    public BrowserTabViewModel? ActiveTab
    {
        get => _activeTab;
        private set
        {
            if (SetProperty(ref _activeTab, value)) OnPropertyChanged(nameof(AddressText));
        }
    }

    public string AddressText => ActiveTab?.Url ?? "";

    public bool IsNewTabMenuOpen { get => _isNewTabMenuOpen; set => SetProperty(ref _isNewTabMenuOpen, value); }

    public ICommand ToggleNewTabMenuCommand { get; }
    public ICommand OpenInventoryCommand { get; }

    private BrowserTabViewModel AddTab(string key, string title, string url, ViewModelBase content, bool canClose)
    {
        var tab = new BrowserTabViewModel(key, title, url, content, canClose, SelectTab, CloseTab);
        Tabs.Add(tab);
        return tab;
    }

    private void SelectTab(BrowserTabViewModel tab)
    {
        foreach (var t in Tabs) t.IsActive = ReferenceEquals(t, tab);
        ActiveTab = tab;
        IsNewTabMenuOpen = false;
    }

    private void CloseTab(BrowserTabViewModel tab)
    {
        if (!tab.CanClose) return;

        int index = Tabs.IndexOf(tab);
        if (index < 0) return;

        Tabs.Remove(tab);

        // If the closed tab was in front, fall back to its neighbour
        if (ReferenceEquals(tab, ActiveTab) && Tabs.Count > 0)
            SelectTab(Tabs[Math.Min(index, Tabs.Count - 1)]);
    }

    // Opens the inventory tab, or focuses it if it is already open
    private void OpenInventory()
    {
        var existing = Tabs.FirstOrDefault(t => t.Key == InventoryKey);
        if (existing is null)
            existing = AddTab(InventoryKey, "Inventory", "https://ingat/inventory.com", new InventoryViewModel(), true);

        SelectTab(existing);
    }
}