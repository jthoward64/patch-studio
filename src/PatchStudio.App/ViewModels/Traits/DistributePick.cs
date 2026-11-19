// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A target of the Distribute section: one the records are given already, or a group or record to give them to.</summary>
/// <param name="Given">The target as given; null for one picked to give them to.</param>
/// <param name="Group">The NPCs to give them to.</param>
/// <param name="Into">The record to give them into.</param>
/// <param name="IntoType">That record's type.</param>
internal sealed record DistributePick(DistributionTarget? Given, NpcGroup? Group = null, FormKey? Into = null, string? IntoType = null)
{
    /// <summary>The target given with the level and count typed, where it takes them.</summary>
    public DistributionTarget Target(short level, short count) => Given ?? (Group is { } group
        ? Distributions.To(group, count)
        : Distributions.Into(Into!.Value, IntoType!, level, count));
}
