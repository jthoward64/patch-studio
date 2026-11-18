// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <param name="Name">What the user sees, such as the mod's name.</param>
/// <param name="RecordTypes">The record types it can show, by name, such as <c>Armor</c>.</param>
/// <param name="Description">What the preview shows.</param>
public sealed record PreviewInfo(string Name, IReadOnlySet<string> RecordTypes, string? Description = null);
