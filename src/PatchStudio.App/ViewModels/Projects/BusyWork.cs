// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Windows.Input;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Work that holds up the record list and most else.</summary>
/// <param name="Text">What is being done.</param>
/// <param name="Done">How much is done, from 0 to 1; null when that is not known.</param>
/// <param name="Cancel">Stops it; null when it cannot be stopped.</param>
/// <param name="Timed">Whether it can run long enough to be told how long it has left.</param>
/// <param name="Finish">Says the user is done, for work that waits for them; null otherwise.</param>
/// <param name="Counted">Whether it runs an outside program, so how long it has run is told while how long it has left is not.</param>
/// <param name="Log">What its programs say as they go; null for work that runs none.</param>
internal sealed record BusyWork(string Text, double? Done, ICommand? Cancel = null, bool Timed = false, ICommand? Finish = null, bool Counted = false, ToolLog? Log = null);
