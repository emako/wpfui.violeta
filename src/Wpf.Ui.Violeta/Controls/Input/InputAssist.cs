using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wpf.Ui.Violeta.Controls;

/// <summary>
/// Attached properties for text input appearance and interaction.
/// </summary>
public static class InputAssist
{
    /// <summary>
    /// Places the caret at the corresponding end of a single line when its horizontal padding is clicked.
    /// </summary>
    public static readonly DependencyProperty PlaceCaretOnPaddingClickProperty =
        DependencyProperty.RegisterAttached(
            "PlaceCaretOnPaddingClick",
            typeof(bool),
            typeof(InputAssist),
            new PropertyMetadata(false, OnPlaceCaretOnPaddingClickChanged));

    public static bool GetPlaceCaretOnPaddingClick(DependencyObject element) => (bool)element.GetValue(PlaceCaretOnPaddingClickProperty);

    public static void SetPlaceCaretOnPaddingClick(DependencyObject element, bool value) => element.SetValue(PlaceCaretOnPaddingClickProperty, value);

    private static void OnPlaceCaretOnPaddingClickChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            textBox.AddHandler(Mouse.MouseDownEvent, new MouseButtonEventHandler(OnTextBoxMouseDown), handledEventsToo: true);
        }
        else
        {
            textBox.RemoveHandler(Mouse.MouseDownEvent, new MouseButtonEventHandler(OnTextBoxMouseDown));
        }
    }

    private static void OnTextBoxMouseDown(object sender, MouseButtonEventArgs e)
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

    public static readonly DependencyProperty PrefixProperty =
        DependencyProperty.RegisterAttached(
            "Prefix",
            typeof(object),
            typeof(InputAssist),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    public static object? GetPrefix(DependencyObject element) => element.GetValue(PrefixProperty);

    public static void SetPrefix(DependencyObject element, object? value) => element.SetValue(PrefixProperty, value);

    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.RegisterAttached(
            "Suffix",
            typeof(object),
            typeof(InputAssist),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    public static object? GetSuffix(DependencyObject element) => element.GetValue(SuffixProperty);

    public static void SetSuffix(DependencyObject element, object? value) => element.SetValue(SuffixProperty, value);
}
