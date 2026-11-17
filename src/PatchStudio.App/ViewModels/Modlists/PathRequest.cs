// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Modlists;

/// <param name="Title">What the picker asks for.</param>
/// <param name="Folder">A folder rather than a file.</param>
internal sealed record PathRequest(string Title, bool Folder);
