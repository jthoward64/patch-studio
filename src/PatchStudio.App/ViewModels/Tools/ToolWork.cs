// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.ViewModels.Tools;

/// <summary>The work of setting up and running a tool.</summary>
/// <param name="Say">Shows what is being done, with a way to stop it; null while the user is asked something.</param>
/// <param name="Cancel">Stops it.</param>
/// <param name="Log">What its programs say as they go, which what it shows carries; null for work that runs none.</param>
/// <param name="UntilDone">Shows the text with a Done button and returns once it is pressed; null for work that cannot wait for the user.</param>
internal sealed record ToolWork(Action<string?> Say, CancellationToken Cancel, ToolLog? Log = null, Action<string>? UntilDone = null);
