// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists.Bash;
using PatchStudio.Core.Tests.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Bash;

public sealed class BashTagsTests
{
    [Fact]
    public void APluginHasTheTagsOfItsHeaderAndTheMasterlistLessThoseTheMasterlistTakesAway()
    {
        using var tree = new TempTree();
        var loot = new SkyrimMod(ModKey.FromFileName("Open World Loot.esp"), SkyrimRelease.SkyrimSE);
        loot.ModHeader.Description = "Loot rebalanced.\n{{BASH:Delev, Relev}}";
        var dread = new SkyrimMod(ModKey.FromFileName("Dead Man's Dread Distribution.esp"), SkyrimRelease.SkyrimSE);
        dread.ModHeader.Description = "{{BASH:Relev,Invent.Add}}";
        var plain = new SkyrimMod(ModKey.FromFileName("Plain.esp"), SkyrimRelease.SkyrimSE);
        var data = SetArmors.Data(tree, loot, dread, plain);

        BashTags.Of(data).For(loot).ShouldBe(["Delev", "Relev", "Invent.Change"], ignoreOrder: true);
        BashTags.Of(data).For(dread).ShouldBe(["Relev", "Invent.Add"], ignoreOrder: true);
        BashTags.Of(data).For(plain).ShouldBeEmpty();

        tree.File($"{TestAmethyst.Skyrim}/profiles/P/mods/Dead Man's Dread Distribution/Dead Man's Dread Distribution_DISTR.ini", "");
        var withIni = SetArmors.Data(tree, loot, dread, plain);

        BashTags.Of(withIni).For(dread).ShouldBeEmpty();
    }
}
