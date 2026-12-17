// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class MeshShapeFeaturesTests
{
    [Fact]
    public void AnArmorReadsItsGarmentWordsSlotsAndGameButNoKeywords()
    {
        var skyrim = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = skyrim.Keywords.AddNew("ArmorCuirass");
        var framework = new SkyrimMod(ModKey.FromFileName("SexLabAroused.esm"), SkyrimRelease.SkyrimSE);
        var thong = framework.Keywords.AddNew("SLA_ThongT");
        var outfit = new SkyrimMod(ModKey.FromFileName("Outfit.esp"), SkyrimRelease.SkyrimSE);
        var armor = outfit.Armors.AddNew("RedThongBikini");
        armor.Name = "Red Bikini (Lace)";
        armor.Keywords = [cuirass.ToLink(), thong.ToLink()];
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        var modlist = new TestModlist(GameRelease.SkyrimSE, skyrim, framework, outfit);

        var features = MeshShapeFeatures.Of(modlist.Context(armor), _ => null, modlist);

        features.Keys.ShouldBe(["slot32", "word:THONG", "word:BIKINI", "word:LACE", "game:Skyrim"], ignoreOrder: true);
    }

    [Fact]
    public void EveryClothReadingHasItsOwnNameAndIsMissingWhereAbsent()
    {
        MeshShapeFeatures.Raw.Select(r => r.Name).ShouldBeUnique();
        MeshShapeFeatures.Absent("Pelvis.Front.Left.0.Opaque").ShouldBe(double.NaN);
        MeshShapeFeatures.Absent("Under.Front.0.89.Swinging").ShouldBe(double.NaN);
    }
}
