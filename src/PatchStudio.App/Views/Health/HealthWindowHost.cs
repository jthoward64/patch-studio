// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using Avalonia.Controls;
using Avalonia.Input;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Health;

/// <summary>Keeps at most one Health Checks window over the main one, which stays usable, for as long as its project is shown.</summary>
/// <param name="owner">The window it stands over; null when there is none.</param>
internal sealed class HealthWindowHost(Func<Window?> owner)
{
    private HealthWindow? _window;
    private IDisposable _opening = Disposable.Empty;

    /// <summary>Closes the last project's window and opens this one's whenever it asks.</summary>
    /// <param name="project">The project now shown; null for none.</param>
    public void Follow(ProjectViewModel? project)
    {
        _opening.Dispose();
        _window?.Close();
        _opening = project is null ? Disposable.Empty : project.Health.Open.Subscribe(_ => Show(project));
    }

    private void Show(ProjectViewModel project)
    {
        if (_window is { } open)
        {
            if (open.WindowState == WindowState.Minimized)
            {
                open.WindowState = WindowState.Normal;
            }
            open.Activate();
            return;
        }
        if (owner() is not { } over)
        {
            return;
        }
        var window = _window = new HealthWindow(project.Health);
        window.KeyBindings.AddRange([
            new KeyBinding { Gesture = KeyGesture.Parse("Ctrl+Z"), Command = project.Undo },
            new KeyBinding { Gesture = KeyGesture.Parse("Ctrl+Shift+Z"), Command = project.Redo },
            new KeyBinding { Gesture = KeyGesture.Parse("Ctrl+Y"), Command = project.Redo },
        ]);
        window.Closed += (_, _) =>
        {
            project.Health.List.Close();
            _window = null;
        };
        window.Show(over);
    }
}
