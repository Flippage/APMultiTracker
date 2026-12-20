using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace APMultiTracker;

/// <summary>The randomizers panel in its own window, e.g. on a second screen or over the game. Closing it hides the panel.</summary>
public sealed class RandomizerWindow : Window
{
    public RandomizerPanel Panel { get; } = new() { Detached = true };
    private bool _quiet;

    public RandomizerWindow()
    {
        Title = "Randomizers";
        Icon = App.Current.MainWindow?.Icon;
        MinWidth = 280; MinHeight = 240;
        Background = (Brush)FindResource("CardBrush");
        Foreground = (Brush)FindResource("TextBrush");
        FontFamily = (FontFamily)FindResource("UiFont");
        FontSize = 14;
        UseLayoutRounding = true;
        Content = new Border { Padding = new Thickness(14, 10, 10, 10), Child = Panel };
        Topmost = App.Config.RandomizersOnTop;

        var c = App.Config;
        Width = c.RandomizersWidth >= MinWidth ? c.RandomizersWidth : 400;
        Height = c.RandomizersHeight >= MinHeight ? c.RandomizersHeight : 620;
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                              SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var visible = Rect.Intersect(screen, new Rect(c.RandomizersLeft, c.RandomizersTop, Width, Height));
        if (c.RandomizersWidth > 0 && !visible.IsEmpty && visible.Width > 100 && visible.Height > 60)   // else that monitor is gone
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = c.RandomizersLeft; Top = c.RandomizersTop;
        }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;

        SourceInitialized += (_, _) => Native.StyleTitleBar(new WindowInteropHelper(this).Handle);
        Closing += OnClosing;
        Closed += (_, _) => Panel.Detach();
    }

    /// <summary>Close because the panel is moving back into the Tracker (or was hidden there), not because of the X.</summary>
    public void CloseQuietly()
    {
        _quiet = true;
        Close();
    }

    public void RememberPlacement()
    {
        if (App.DemoMode || !IsLoaded) return;
        var b = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds;
        if (b.IsEmpty || b.Width < 100) return;
        var c = App.Config;
        c.RandomizersLeft = b.Left; c.RandomizersTop = b.Top; c.RandomizersWidth = b.Width; c.RandomizersHeight = b.Height;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        RememberPlacement();
        if (!_quiet && !App.IsExiting) App.Config.ShowRandomizers = false;
        App.SaveConfig();
    }
}
