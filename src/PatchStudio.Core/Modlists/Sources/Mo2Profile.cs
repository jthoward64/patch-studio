// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.ModManagers.Mo2;

namespace PatchStudio.Core.Modlists.Sources;

/// <param name="Instance">The instance's <c>ModOrganizer.ini</c>.</param>
/// <param name="Profile">The profile's name.</param>
public sealed record Mo2Profile(string Instance, string Profile) : ModlistSource
{
    public override DataSource Open() => Mo2Source.FromInstance(Instance, Profile);

    public override GameRelease? ReadGame() => Untrusted.Try(() => Mo2Instance.Load(Instance))?.Game.Release;
}
