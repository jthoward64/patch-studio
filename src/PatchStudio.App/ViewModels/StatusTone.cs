// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels;

internal enum StatusTone
{
    Plain,

    Error,

    /// <summary>A long job finished; shown so only briefly, then plain.</summary>
    Done,
}
