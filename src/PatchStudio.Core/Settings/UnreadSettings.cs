// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Settings;

/// <summary>A settings file that is there but could not be read.</summary>
/// <param name="Path">The file.</param>
/// <param name="KeptAs">What it is renamed to when settings are first saved in its place.</param>
public sealed record UnreadSettings(string Path, string KeptAs);
