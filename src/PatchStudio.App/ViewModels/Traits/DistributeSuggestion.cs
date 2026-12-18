// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A leveled list, vendor or container suggested for the selected items, holding items like them.</summary>
/// <param name="Holder">The list or container.</param>
/// <param name="HolderType">Its record type.</param>
/// <param name="Level">The level like items sit at in it.</param>
/// <param name="Line">What it is called, with its kind and level.</param>
/// <param name="Tip">The like items it holds.</param>
internal sealed record DistributeSuggestion(FormKey Holder, string HolderType, short Level, string Line, string Tip)
{
    public string AddName => Formats.Format(Formats.DistributeSuggestedAddNamed, Line);
}
