// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games;

/// <summary>Follows a game's records to the effects they carry.</summary>
internal interface IRecordEffects
{
    /// <returns>The costliest effect the record carries; <see cref="CarriedEffect.None"/> when it carries none; null when a record it links to is missing.</returns>
    CarriedEffect? Of(IMajorRecordGetter record);
}
