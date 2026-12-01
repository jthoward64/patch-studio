// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia.Input;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>The mouse's back and forward buttons step through the record list as Ctrl+Q and Ctrl+E do, and with Shift as Ctrl+Shift+Q and Ctrl+Shift+E.</summary>
internal static class MouseSteps
{
    /// <param name="window">Where the buttons are pressed.</param>
    /// <param name="list">The record list stepped through; null while none is open.</param>
    public static void Attach(InputElement window, Func<RecordListViewModel?> list) =>
        // seen on the way down, before a control under the pointer can take the press
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            var forward = e.GetCurrentPoint(window).Properties.PointerUpdateKind switch
            {
                PointerUpdateKind.XButton2Pressed => true,
                PointerUpdateKind.XButton1Pressed => false,
                _ => (bool?)null,
            };
            if (forward is not { } next || list() is not { } records)
            {
                return;
            }
            var done = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            var step = (next, done) switch
            {
                (true, false) => records.SelectNext,
                (false, false) => records.SelectPrevious,
                (true, true) => records.DoneAndNext,
                (false, true) => records.DoneAndPrevious,
            };
            step.Execute().Subscribe();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
}
