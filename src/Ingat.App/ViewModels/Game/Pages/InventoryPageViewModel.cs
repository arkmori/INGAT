using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>The inventory, now a page of the INGAT workstation instead of a browser tab.</summary>
public sealed class InventoryPageViewModel : PageViewModelBase, IDisposable
{
    public InventoryPageViewModel(LogisticsRunService logistics, ISoundEffects? sfx = null) : base("Inventory")
    {
        Inventory = new InventoryViewModel(logistics, sfx);
    }

    public InventoryViewModel Inventory { get; }

    public override void Refresh() => Inventory.Refresh();

    public void Dispose() => Inventory.Dispose();
}
