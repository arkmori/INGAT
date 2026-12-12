using System.Windows.Input;

namespace Ingat.App.ViewModels.Browser;

/// <summary>
/// The "Mega Byte Warehouse" tab: a download site covered in ads. Only one button on it is the genuine download
/// button (the big green one in the middle); everything else is bait. The browser decides what each click means.
/// </summary>
public sealed class FakeDownloadSiteViewModel : ViewModelBase
{
    public const string Title = "Mega Byte Warehouse";
    public const string Url = "https://megabyte-warehouse.example/files/Very_Important_Document_FINAL.zip";

    public FakeDownloadSiteViewModel(Action<string> onFakeButton, Action onRealButton)
    {
        FakeButtonCommand = new RelayCommand(parameter => onFakeButton(parameter as string ?? "button"));
        RealButtonCommand = new RelayCommand(onRealButton);
    }

    /// <summary>Any ad or decoy on the page. The parameter is the name of the button.</summary>
    public ICommand FakeButtonCommand { get; }

    /// <summary>The genuine download button in the middle of the page.</summary>
    public ICommand RealButtonCommand { get; }
}
