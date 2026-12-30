// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using Avalonia.Controls;
using Avalonia.Input;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views;

/// <summary>Keeps at most one window of a kind over the main one, which stays usable, for as long as its project is shown.</summary>
/// <param name="owner">The window it stands over; null when there is none.</param>
/// <param name="opens">Given a project and what shows the window, calls that whenever the project asks for it, until disposed.</param>
/// <param name="make">Makes the project's window.</param>
/// <param name="closed">Told when it closes.</param>
internal sealed class SideWindowHost(Func<Window?> owner, Func<ProjectViewModel, Action, IDisposable> opens, Func<ProjectViewModel, Window> make, Action<ProjectViewModel> closed)
{
    private Window? _window;
    private IDisposable _opening = Disposable.Empty;

    /// <summary>Closes the last project's window and opens this one's whenever it asks.</summary>
    /// <param name="project">The project now shown; null for none.</param>
    public void Follow(ProjectViewModel? project)
    {
        _opening.Dispose();
        _window?.Close();
        _opening = project is null ? Disposable.Empty : opens(project, () => Show(project));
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
        var window = _window = make(project);
        window.KeyBindings.AddRange([
            new KeyBinding { Gesture = KeyGesture.Parse("Ctrl+Z"), Command = project.Undo },
            new KeyBinding { Gesture = KeyGesture.Parse("Ctrl+Shift+Z"), Command = project.Redo },
            new KeyBinding { Gesture = KeyGesture.Parse("Ctrl+Y"), Command = project.Redo },
        ]);
        window.Closed += (_, _) =>
        {
            closed(project);
            _window = null;
        };
        window.Show(over);
    }
}
