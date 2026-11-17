// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Name">What the user sees, such as the mod's name.</param>
/// <param name="Description">What the preview shows.</param>
public sealed record PreviewInfo(string Name, string? Description = null);

/// <param name="Label">What is shown, such as "Material".</param>
/// <param name="Value">How the mod shows it.</param>
/// <param name="Source">What decides the value, such as the keyword it was read from.</param>
public sealed record PreviewRow(string Label, string Value, string? Source = null);

/// <summary>How a mod will show a record in game, once runtime frameworks and the project's Edits apply.</summary>
public interface IRecordPreview
{
    /// <summary>Identity and description.</summary>
    PreviewInfo Info { get; }

    /// <summary>The rows the mod shows for the record; empty when it does not show the record.</summary>
    /// <param name="record">The record as the plugins leave it.</param>
    /// <param name="effective">Its keywords, name and fields once runtime frameworks and the project's Edits apply.</param>
    IReadOnlyList<PreviewRow> Show(IRecordContext record, EffectiveRecord effective);
}
