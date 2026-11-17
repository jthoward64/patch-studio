// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <param name="Name">What the user sees, such as the mod's name.</param>
/// <param name="Description">What the preview shows.</param>
public sealed record PreviewInfo(string Name, string? Description = null);
