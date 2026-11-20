// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels;

/// <summary>What the status bar says, and whether it reports a failure or a finished job.</summary>
internal sealed record StatusMessage(string Text, StatusTone Tone = StatusTone.Plain)
{
    public bool IsError => Tone == StatusTone.Error;

    public bool IsDone => Tone == StatusTone.Done;
}
