// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace PatchStudio.Views.Controls;

/// <summary>Brings the setting a window is asked to highlight into view and focuses it once the window opens.</summary>
internal static class SettingAnchor
{
    /// <summary>The key a setting's control answers to.</summary>
    public static readonly AttachedProperty<string?> KeyProperty = AvaloniaProperty.RegisterAttached<Control, string?>("Key", typeof(SettingAnchor));

    /// <summary>The key of the setting a window highlights; nothing is when no control carries it.</summary>
    public static readonly AttachedProperty<string?> HighlightProperty = AvaloniaProperty.RegisterAttached<Window, string?>("Highlight", typeof(SettingAnchor));

    static SettingAnchor() => HighlightProperty.Changed.AddClassHandler<Window>((window, e) =>
    {
        if (e.OldValue is not null || e.NewValue is null)
        {
            return;
        }
        if (window.IsVisible)
        {
            Post(window);
        }
        else
        {
            window.Opened += (_, _) => Post(window);
        }
    });

    public static string? GetKey(Control control) => control.GetValue(KeyProperty);

    public static void SetKey(Control control, string? value) => control.SetValue(KeyProperty, value);

    public static string? GetHighlight(Window window) => window.GetValue(HighlightProperty);

    public static void SetHighlight(Window window, string? value) => window.SetValue(HighlightProperty, value);

    private static void Post(Window window) => Dispatcher.UIThread.Post(() => Highlight(window), DispatcherPriority.Loaded);

    private static void Highlight(Window window)
    {
        if (GetHighlight(window) is not { } key || window.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => GetKey(c) == key) is not { } anchored)
        {
            return;
        }
        anchored.BringIntoView();
        var focusable = anchored.Focusable ? anchored : anchored.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(c => c.Focusable && c.IsEffectivelyEnabled);
        focusable?.Focus(NavigationMethod.Tab);
    }
}
