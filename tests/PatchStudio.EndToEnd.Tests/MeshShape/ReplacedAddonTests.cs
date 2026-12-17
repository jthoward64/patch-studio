// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>An armor's meshes as the project's Edits leave its armor addons.</summary>
public sealed class ReplacedAddonTests
{
    [Fact]
    public void AnArmorIsDrawnFromTheAddonAnEditReplacesItsOwnWith()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "3ba", "3ba", new Mutagen.Bethesda.Plugins.FormKey(game.Master.ModKey, 0x013746));
        var outfits = game.Mod("Outfits");
        var guard = SkyrimWearers.Outfit(game, outfits, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body);
        var barbarian = SkyrimWearers.Outfit(game, outfits, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body);
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = ListedRecord.Of(session, guard.FormKey);
        var replaced = EffectiveContext.Of(armor, [new Edit(guard.FormKey, new ReplaceLinks(guard.Armature[0].FormKey, barbarian.Armature[0].FormKey))], session.Modlist);

        ModelAssets.Files(session, armor).Select(f => f.Path).ShouldContain(p => p.Contains("guard", StringComparison.Ordinal));
        var drawn = ModelAssets.Files(session, replaced).Select(f => f.Path).ToList();
        drawn.ShouldContain(p => p.Contains("barbarian", StringComparison.Ordinal));
        drawn.ShouldNotContain(p => p.Contains("guard", StringComparison.Ordinal));
    }
}
