using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Violeta.Behaviors;

namespace Wpf.Ui.Violeta.Controls;

internal sealed class PlaceCaretOnPaddingClickBehavior : Behavior
{
    public PlaceCaretOnPaddingClickBehavior()
        : base(Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseDown), handledEventsToo: true)
    {
    }

    private static void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        // WPF focuses the box but skips caret placement outside its text view.
        if (e.ChangedButton != MouseButton.Left || e.ClickCount != 1 || Keyboard.Modifiers != ModifierKeys.None
            || sender is not TextBox { IsKeyboardFocused: true } textBox
            || e.OriginalSource is not Border border || border.TemplatedParent != textBox
            || textBox.Template?.FindName("PART_ContentHost", textBox) is not FrameworkElement host
            || textBox.LineCount != 1)
        {
            return;
        }

        double x = e.GetPosition(host).X;
        if (x >= host.ActualWidth)
        {
            textBox.CaretIndex = textBox.Text.Length;
        }
        else if (x < 0)
        {
            textBox.CaretIndex = 0;
        }
    }
}
