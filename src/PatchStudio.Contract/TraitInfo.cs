// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <param name="Name">Unique within the patcher; qualified as <c>patcherId:name</c> elsewhere.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What applying it means.</param>
/// <param name="Category">Groups Traits in the UI, such as a slot or a material.</param>
/// <param name="ExclusiveGroup">Traits sharing a group exclude each other on one record.</param>
/// <param name="Icon">Shown beside its name.</param>
public sealed record TraitInfo(
    string Name, string DisplayName, string? Description = null, string? Category = null, string? ExclusiveGroup = null, PreviewIcon? Icon = null);
