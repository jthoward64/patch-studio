// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Games;

/// <summary>Follows a game's records to the effects they carry.</summary>
internal interface IRecordEffects
{
    /// <returns>The keywords of the costliest effect the record carries; empty when it carries none; null when a record it links to is missing.</returns>
    IReadOnlySet<FormKey>? Of(IMajorRecordGetter record);
}
