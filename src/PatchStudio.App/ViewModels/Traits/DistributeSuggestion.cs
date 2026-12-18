// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A place suggested for the selected records: a leveled list, vendor or container holding items like them, NPCs wearing outfits like
/// them, or a worn outfit like them to join as an alternative.</summary>
/// <param name="Line">What it is called.</param>
/// <param name="Tip">Why it is suggested and what taking it does.</param>
/// <param name="Target">Where they are given; null for a join.</param>
/// <param name="Joins">The worn outfit the selected one joins; null for a place to give it.</param>
internal sealed record DistributeSuggestion(string Line, string Tip, DistributionTarget? Target, FormKey? Joins = null)
{
    public string Verb => Joins is null ? Strings.DistributeSuggestedAdd : Strings.DistributeSuggestedJoin;

    public string AddName => Formats.Format(Joins is null ? Formats.DistributeSuggestedAddNamed : Formats.DistributeSuggestedJoinNamed, Line);
}
