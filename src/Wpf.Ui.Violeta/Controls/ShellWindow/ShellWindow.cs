using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Ui.Appearance;
using Wpf.Ui.Violeta.Appearance;
using Wpf.Ui.Violeta.Win32;

namespace Wpf.Ui.Violeta.Controls;

/// <summary>
/// A custom WinUI Window with more convenience methods.
/// </summary>
public partial class ShellWindow : Window
{
    /// <summary>
    /// Gets contains helper for accessing this window handle.
    /// </summary>
    protected WindowInteropHelper InteropHelper
        => field ??= new WindowInteropHelper(this);

    public static readonly DependencyProperty WindowCornerPreferenceProperty = DependencyProperty.Register(
        nameof(WindowCornerPreference),
        typeof(WindowCornerPreference),
        typeof(ShellWindow),
        new PropertyMetadata(WindowCornerPreference.Round, OnWindowCornerPreferenceChanged)
    );

    public static readonly DependencyProperty WindowBackdropTypeProperty = DependencyProperty.Register(
        nameof(WindowBackdropType),
        typeof(WindowBackdropPreference),
        typeof(ShellWindow),
        new PropertyMetadata(WindowBackdropPreference.None, OnWindowBackdropTypeChanged)
    );

    public static readonly DependencyProperty ExtendsContentIntoTitleBarProperty =
        DependencyProperty.Register(
            nameof(ExtendsContentIntoTitleBar),
            typeof(bool),
            typeof(ShellWindow),
            new PropertyMetadata(false, OnExtendsContentIntoTitleBarChanged)
        );

    /// <summary>
    /// Gets or sets a value determining corner preference for current <see cref="Window"/>.
    /// </summary>
    public WindowCornerPreference WindowCornerPreference
    {
        get => (WindowCornerPreference)GetValue(WindowCornerPreferenceProperty);
        set => SetValue(WindowCornerPreferenceProperty, value);
    }

    /// <summary>
    /// Gets or sets a value determining preferred backdrop type for current <see cref="Window"/>.
    /// </summary>
    public WindowBackdropPreference WindowBackdropType
    {
        get => (WindowBackdropPreference)GetValue(WindowBackdropTypeProperty);
        set => SetValue(WindowBackdropTypeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the default title bar of the window should be hidden to create space for app content.
    /// </summary>
    public bool ExtendsContentIntoTitleBar
    {
        get => (bool)GetValue(ExtendsContentIntoTitleBarProperty);
        set => SetValue(ExtendsContentIntoTitleBarProperty, value);
    }

    public ShellWindow()
    {
        SetResourceReference(StyleProperty, typeof(ShellWindow));
        ThemeManager.Changed += OnApplicationThemeChanged;

        // SizeToContent can destroy the native system menu *after* SourceInitialized /
        // caption chrome have already cleared WS_SYSMENU. Re-check whenever the HWND
        // size changes for auto-sized windows (cheap no-op when the menu handle is intact).
        SizeChanged += OnSizeChangedEnsureSystemMenu;
    }

    static ShellWindow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ShellWindow),
            new FrameworkPropertyMetadata(typeof(ShellWindow))
        );
    }

    protected override void OnClosed(EventArgs e)
    {
        SizeChanged -= OnSizeChangedEnsureSystemMenu;
        ThemeManager.Changed -= OnApplicationThemeChanged;
        base.OnClosed(e);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        OnCornerPreferenceChanged(default, WindowCornerPreference);
        OnExtendsContentIntoTitleBarChanged(default, ExtendsContentIntoTitleBar);
        OnBackdropTypeChanged(default, WindowBackdropType);

        // The first SizeToContent pass still counts the system frame that WindowChrome has just removed,
        // leaving a frame-wide blank on the right and bottom until the window is measured again.
        if (SizeToContent != SizeToContent.Manual)
        {
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// First layout/render is complete. This is the earliest reliable point where
    /// <see cref="SizeToContent"/> has usually finished resizing the HWND, so restore
    /// the system menu if that resize wiped it while custom chrome had <c>WS_SYSMENU</c> off.
    /// </summary>
    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        EnsureSystemMenuAfterLayout();
    }

    private void OnApplicationThemeChanged(ApplicationTheme currentApplicationTheme, Color systemAccent)
    {
        // Re-apply so immersive dark mode and Violeta backdrop brushes follow the new theme.
        // Dispatcher: if an app still calls ApplicationThemeManager.Apply, WindowBackgroundManager
        // would otherwise overwrite the backdrop with Mica after Changed returns.
        _ = Dispatcher.InvokeAsync(ReapplyCurrentBackdrop, DispatcherPriority.Normal);
    }

    private void ReapplyCurrentBackdrop()
    {
        if (!IsLoaded || InteropHelper.Handle == IntPtr.Zero)
        {
            return;
        }

        OnBackdropTypeChanged(WindowBackdropType, WindowBackdropType);
    }

    /// <summary>
    /// Private <see cref="WindowCornerPreference"/> property callback.
    /// </summary>
    private static void OnWindowCornerPreferenceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ShellWindow window)
            return;

        if (e.OldValue == e.NewValue)
            return;

        window.OnCornerPreferenceChanged(
            (WindowCornerPreference)e.OldValue,
            (WindowCornerPreference)e.NewValue
        );
    }

    /// <summary>
    /// This virtual method is called when <see cref="WindowCornerPreference"/> is changed.
    /// </summary>
    protected virtual void OnCornerPreferenceChanged(WindowCornerPreference oldValue, WindowCornerPreference newValue)
    {
        if (InteropHelper.Handle == IntPtr.Zero)
        {
            return;
        }

        _ = CornerHelper.SetWindowCorner(InteropHelper.Handle, newValue);
    }

    /// <summary>
    /// Private <see cref="WindowBackdropType"/> property callback.
    /// </summary>
    private static void OnWindowBackdropTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ShellWindow window)
        {
            return;
        }

        if (e.OldValue == e.NewValue)
        {
            return;
        }

        window.OnBackdropTypeChanged((WindowBackdropPreference)e.OldValue, (WindowBackdropPreference)e.NewValue);
    }

    /// <summary>
    /// This virtual method is called when <see cref="WindowBackdropType"/> is changed.
    /// </summary>
    protected virtual void OnBackdropTypeChanged(WindowBackdropPreference oldValue, WindowBackdropPreference newValue)
    {
        if (InteropHelper.Handle == IntPtr.Zero)
        {
            return;
        }

        // Glass frame is applied before the support check. On Wine (reported as 6.1) that still
        // punches the whole client area, and nothing paints a background afterwards.
        WindowBackdropPreference effective = WindowBackdrop.IsSupported(newValue)
            ? newValue
            : WindowBackdropPreference.None;

        _ = WindowBackdrop.SetWindowChrome(this, effective);

        if (effective == WindowBackdropPreference.None)
        {
            _ = WindowBackdrop.RemoveBackdrop(this);

            return;
        }

        if (!ExtendsContentIntoTitleBar)
        {
            throw new InvalidOperationException(
                $"Cannot apply backdrop effect if {nameof(ExtendsContentIntoTitleBar)} is false."
            );
        }

        if (WindowBackdrop.IsSupported(newValue) && WindowBackdrop.RemoveBackground(this))
        {
            _ = WindowBackdrop.ApplyBackdrop(this, newValue);
            _ = WindowBackdrop.RemoveTitlebarBackground(this);
        }
    }

    /// <summary>
    /// Private <see cref="ExtendsContentIntoTitleBar"/> property callback.
    /// </summary>
    private static void OnExtendsContentIntoTitleBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ShellWindow window)
            return;

        if (e.OldValue == e.NewValue)
            return;

        window.OnExtendsContentIntoTitleBarChanged((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>
    /// This virtual method is called when <see cref="ExtendsContentIntoTitleBar"/> is changed.
    /// </summary>
    protected virtual void OnExtendsContentIntoTitleBarChanged(bool oldValue, bool newValue)
    {
        //SetCurrentValue(WindowStyleProperty, WindowStyle.SingleBorderWindow);
        _ = WindowBackdrop.RemoveWindowTitlebarContents(this);
    }

    /// <summary>
    /// Handles size changes that may accompany <see cref="SizeToContent"/> layout passes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Failure mode this defends against:
    /// </para>
    /// <list type="number">
    /// <item>
    /// <description>
    /// Custom chrome clears <c>WS_SYSMENU</c> (<see cref="WindowBackdrop.RemoveWindowTitlebarContents"/> /
    /// <see cref="CaptionButtonBar"/>) so OS caption buttons do not fight the in-client TitleBar.
    /// The existing system-menu HMENU normally survives that style change.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// With <see cref="SizeToContent"/> set to Width, Height, or WidthAndHeight, WPF resizes the
    /// HWND to fit measured content. That resize can destroy the system-menu object, after which
    /// <c>GetSystemMenu(hwnd, false)</c> returns null.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// Because <c>WS_SYSMENU</c> is already off, Windows will not recreate the menu. Caption
    /// right-click (WindowChrome <c>WM_NCRBUTTONUP</c> → <c>SystemCommands.ShowSystemMenu</c>)
    /// then appears to do nothing — while the same ContentWindow / ShellWindow works fine when
    /// sized manually (Gallery dialogs without SizeToContent).
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// Fixed-size windows (<see cref="SizeToContent.Manual"/>) skip the check on SizeChanged;
    /// <see cref="OnContentRendered"/> still runs once as a safety net.
    /// </para>
    /// </remarks>
    private void OnSizeChangedEnsureSystemMenu(object sender, SizeChangedEventArgs e)
    {
        if (SizeToContent == SizeToContent.Manual)
        {
            return;
        }

        EnsureSystemMenuAfterLayout();
    }

    /// <summary>
    /// Recreates the native system menu when SizeToContent (or equivalent HWND resize) wiped it
    /// while custom chrome had already removed <c>WS_SYSMENU</c>. See
    /// <see cref="WindowBackdrop.EnsureSystemMenu(Window)"/> for the Win32 sequence and rationale.
    /// </summary>
    private void EnsureSystemMenuAfterLayout()
    {
        if (InteropHelper.Handle == IntPtr.Zero)
        {
            return;
        }

        _ = WindowBackdrop.EnsureSystemMenu(this);
    }
}
