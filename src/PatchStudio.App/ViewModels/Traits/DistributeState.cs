// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Where the selected records are given and can be given.</summary>
/// <param name="RecordType">Their type.</param>
/// <param name="Records">The records.</param>
/// <param name="Places">Where records of their type can go; none for a type nothing holds.</param>
/// <param name="Given">Where the project's rules give them.</param>
/// <param name="Label">What each target they are given is called.</param>
internal sealed record DistributeState(
    string RecordType, IReadOnlyList<FormKey> Records, IReadOnlyList<DistributionPlace> Places, IReadOnlyList<GivenTarget> Given, Func<DistributionTarget, string> Label)
{
    public static DistributeState None { get; } = new("", [], [], [], target => target.ToString());

    /// <summary>Whether they join NPCs' factions, perks or spells, or are worn as their outfit, rather than going in their inventory, so take no count.</summary>
    public bool Joins => Distribution.NpcList(RecordType) is not null || Distribution.NpcLink(RecordType) is not null;
}
