namespace Ingat.App.Services;

/// <summary>Who the player is for this run. The name is chosen in the opening dialogue.</summary>
public sealed class PlayerSession
{
    public const string DefaultName = "Player 007";
    public const int MaxNameLength = 20;

    private string _name = DefaultName;

    public string Name
    {
        get => _name;
        set => _name = string.IsNullOrWhiteSpace(value) ? DefaultName : value.Trim();
    }
}
