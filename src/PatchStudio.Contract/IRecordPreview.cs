// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>How a mod will show a record in game, once runtime frameworks and the project's Edits apply.</summary>
public interface IRecordPreview
{
    /// <summary>Identity and description.</summary>
    PreviewInfo Info { get; }

    /// <summary>The rows the mod shows for the record; empty when it does not show the record.</summary>
    /// <param name="effective">The record once runtime frameworks and the project's Edits apply; <see cref="EffectiveContext.Base"/> as the plugins leave it.</param>
    IReadOnlyList<PreviewRow> Show(EffectiveContext effective);
}
