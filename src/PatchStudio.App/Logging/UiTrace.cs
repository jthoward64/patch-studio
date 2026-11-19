// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;

namespace PatchStudio.Logging;

/// <summary>Logs what is done in any of the app's windows: clicks, toggles, selections, shortcut keys and windows opening and closing.</summary>
internal static class UiTrace
{
    public const string Category = "Ui";

    private static bool _started;

    /// <summary>Starts logging; once per process, as class handlers outlive every window.</summary>
    public static void Start()
    {
        if (_started)
        {
            return;
        }
        _started = true;
        _ = Button.ClickEvent.AddClassHandler<Button>(Clicked, handledEventsToo: true);
        _ = MenuItem.ClickEvent.AddClassHandler<MenuItem>(Clicked, handledEventsToo: true);
        _ = SelectingItemsControl.SelectionChangedEvent.AddClassHandler<Control>(SelectionChanged, handledEventsToo: true);
        _ = DataGrid.SelectionChangedEvent.AddClassHandler<DataGrid>(SelectionChanged, handledEventsToo: true);
        _ = Window.WindowOpenedEvent.AddClassHandler<Window>((w, _) => Log.For(Category).WindowOpened(w.GetType().Name, w.Title));
        _ = Window.WindowClosedEvent.AddClassHandler<Window>((w, _) => Log.For(Category).WindowClosed(w.GetType().Name, w.Title));
        _ = InputElement.KeyDownEvent.AddClassHandler<TopLevel>(KeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private static void Clicked(Control control, RoutedEventArgs e)
    {
        var log = Log.For(Category);
        if (!ReferenceEquals(e.Source, control) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }
        if (control is ToggleButton toggle)
        {
            log.Toggled(ControlNames.Of(control), toggle.IsChecked switch { true => "on", false => "off", null => "to neither" }, ControlNames.ViewOf(control));
        }
        else
        {
            log.Clicked(ControlNames.Of(control), ControlNames.ViewOf(control));
        }
    }

    private static void SelectionChanged(Control control, SelectionChangedEventArgs e)
    {
        var log = Log.For(Category);
        if (!ReferenceEquals(e.Source, control) || !log.IsEnabled(LogLevel.Debug))
        {
            return;
        }
        if (e.AddedItems.Count > 0)
        {
            log.Selected(ItemNames.Of(e.AddedItems), ControlNames.Of(control), ControlNames.ViewOf(control));
        }
        else if (e.RemovedItems.Count > 0)
        {
            log.Unselected(ControlNames.Of(control), ControlNames.ViewOf(control));
        }
    }

    private static void KeyDown(TopLevel top, KeyEventArgs e)
    {
        var log = Log.For(Category);
        if (!Shortcut(e) || !log.IsEnabled(LogLevel.Debug))
        {
            return;
        }
        var on = e.Source as Control ?? top;
        log.Pressed(new KeyGesture(e.Key, e.KeyModifiers).ToString(), ControlNames.Of(on), ControlNames.ViewOf(on));
    }

    /// <summary>Whether the key does something beyond typing or moving focus: one held with Ctrl, Alt or Meta, a function key, Enter, Escape or Delete.</summary>
    private static bool Shortcut(KeyEventArgs e) =>
        e.Key is not (Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        && ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0
            || e.Key is (>= Key.F1 and <= Key.F24) or Key.Enter or Key.Escape or Key.Delete);
}
