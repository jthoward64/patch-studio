// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;

namespace PatchStudio.Core.Records.Merges;

/// <summary>A leveled list's own fields, those a game's lists lack null.</summary>
/// <param name="ChanceNone">The chance in percent that it gives nothing.</param>
/// <param name="MaxCount">How many entries it gives at most, for Fallout 4's.</param>
/// <param name="Global">The global giving its chance none instead.</param>
/// <param name="Flags">Its flags.</param>
internal sealed record ListFields(Percent? ChanceNone, byte? MaxCount, FormKey? Global, uint Flags)
{
    /// <summary>These under a later plugin's: each field it sets taken from it, flags of both.</summary>
    public ListFields Under(ListFields later)
    {
        ArgumentNullException.ThrowIfNull(later);
        return new(later.ChanceNone ?? ChanceNone, later.MaxCount ?? MaxCount, later.Global ?? Global, Flags | later.Flags);
    }
}
