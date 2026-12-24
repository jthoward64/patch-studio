// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Input;
using Avalonia.Interactivity;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Workspaces;

namespace PatchStudio.Views.Projects;

/// <summary>The mouse's back and forward buttons step through the workspace's list as Ctrl+Q and Ctrl+E do, and with Shift as Ctrl+Shift+Q and Ctrl+Shift+E.</summary>
internal static class MouseSteps
{
    /// <param name="window">Where the buttons are pressed.</param>
    /// <param name="list">The list stepped through; null while none is open or it is held for work.</param>
    public static void Attach(InputElement window, Func<IWorkspaceList?> list) =>
        // seen on the way down, before a control under the pointer can take the press
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            var forward = e.GetCurrentPoint(window).Properties.PointerUpdateKind switch
            {
                PointerUpdateKind.XButton2Pressed => true,
                PointerUpdateKind.XButton1Pressed => false,
                _ => (bool?)null,
            };
            if (forward is not { } next || list() is not { } items)
            {
                return;
            }
            var done = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            var step = (next, done) switch
            {
                (true, false) => items.SelectNext,
                (false, false) => items.SelectPrevious,
                (true, true) => items.DoneAndNext,
                (false, true) => items.DoneAndPrevious,
            };
            step?.Run();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
}
