namespace Ingat.App.Services;

/// <summary>Lets game screens silence the background music for a moment and bring it back.</summary>
public interface IMusicControl
{
    void Suspend();
    void Resume();
}
