using Avalonia;
using Avalonia.Controls;

namespace Ingat.App.Views.Tutorial;

/// <summary>
/// Marks a control the tutorial may spotlight: <c>tut:TutorialTarget.Id="login-form"</c>.
/// The ids live in <see cref="ViewModels.Tutorial.TutorialIds"/>.
/// </summary>
public sealed class TutorialTarget : AvaloniaObject
{
    public static readonly AttachedProperty<string?> IdProperty =
        AvaloniaProperty.RegisterAttached<TutorialTarget, Control, string?>("Id");

    public static string? GetId(Control control) => control.GetValue(IdProperty);
    public static void SetId(Control control, string? value) => control.SetValue(IdProperty, value);
}
