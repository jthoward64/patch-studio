// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>The records a tool made.</summary>
/// <param name="Actions">What it did to them, as actions.</param>
/// <param name="Stored">The records a layer stores for fields its Edits carry.</param>
public sealed record ToolRecords(IReadOnlyList<ProjectAction> Actions, IReadOnlyList<IMajorRecordGetter> Stored)
{
    /// <summary>A tool that makes only files.</summary>
    public static ToolRecords None { get; } = new([], []);
}
