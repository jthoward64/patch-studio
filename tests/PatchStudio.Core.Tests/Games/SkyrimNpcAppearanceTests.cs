// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Drawing;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.Games;

/// <summary>Skyrim's NPC appearance table on an NPC read from a plugin.</summary>
public sealed class SkyrimNpcAppearanceTests : IDisposable
{
    private static readonly INpcAppearance Appearance = KnownGames.For(GameRelease.SkyrimSE).NpcAppearance;

    private readonly TempTree _tree = new();

    private readonly ISkyrimModDisposableGetter _read;

    public SkyrimNpcAppearanceTests()
    {
        var mod = new SkyrimMod(ModKey.FromFileName("Face.esp"), SkyrimRelease.SkyrimSE);
        var headTexture = mod.TextureSets.AddNew("HeadTexture");
        var partTexture = mod.TextureSets.AddNew("PartTexture");
        var alternate = mod.TextureSets.AddNew("AlternateTexture");
        var skinTexture = mod.TextureSets.AddNew("SkinTexture");
        var swapTexture = mod.TextureSets.AddNew("SwapTexture");
        var artTexture = mod.TextureSets.AddNew("ArtTexture");
        mod.TextureSets.AddNew("Unlinked");
        var hair = mod.Colors.AddNew("Hair");
        var swaps = mod.FormLists.AddNew("Swaps");
        swaps.Items.Add(swapTexture);
        var art = mod.ArtObjects.AddNew("Art");
        art.Model = new Model { File = "art.nif", AlternateTextures = [Alternate(artTexture)] };
        var extra = mod.HeadParts.AddNew("Extra");
        var part = mod.HeadParts.AddNew("Part");
        part.ExtraParts.Add(extra);
        part.TextureSet.SetTo(partTexture);
        part.Color.SetTo(hair);
        part.Model = new Model { File = "part.nif", AlternateTextures = [Alternate(alternate)] };
        var addon = mod.ArmorAddons.AddNew("Addon");
        addon.SkinTexture = new GenderedItem<IFormLinkNullableGetter<ITextureSetGetter>>(new FormLinkNullable<ITextureSetGetter>(), skinTexture.ToNullableLink());
        addon.TextureSwapList = new GenderedItem<IFormLinkNullableGetter<IFormListGetter>>(new FormLinkNullable<IFormListGetter>(), swaps.ToNullableLink());
        addon.ArtObject.SetTo(art);
        var skin = mod.Armors.AddNew("Skin");
        skin.Armature.Add(addon);
        var npc = mod.Npcs.AddNew("Face");
        npc.FaceMorph = new NpcFaceMorph { NoseLongVsShort = 0.5f };
        npc.FaceParts = new NpcFaceParts { Nose = 2 };
        npc.TintLayers.Add(new TintLayer { Index = 3, Color = Color.FromArgb(255, 200, 100, 50) });
        npc.TextureLighting = Color.FromArgb(0, 10, 20, 30);
        npc.Height = 1.1f;
        npc.Weight = 60;
        npc.Configuration.Flags = NpcConfiguration.Flag.OppositeGenderAnims | NpcConfiguration.Flag.Female;
        npc.HeadParts.Add(part);
        npc.HairColor.SetTo(hair);
        npc.HeadTexture.SetTo(headTexture);
        npc.WornArmor.SetTo(skin);
        var templated = mod.Npcs.AddNew("Templated");
        templated.Template.SetTo(npc);
        templated.Configuration.TemplateFlags = NpcConfiguration.TemplateFlag.Traits | NpcConfiguration.TemplateFlag.Stats;
        var statsOnly = mod.Npcs.AddNew("StatsOnly");
        statsOnly.Template.SetTo(npc);
        statsOnly.Configuration.TemplateFlags = NpcConfiguration.TemplateFlag.Stats;
        var path = _tree.File("Face.esp");
        mod.WriteToBinary(path, new BinaryWriteParameters { MastersListContent = MastersListContentOption.NoCheck });
        _read = SkyrimMod.Create(SkyrimRelease.SkyrimSE).FromPath(path).Construct();
    }

    [Fact]
    public void EveryFieldReadsAndCopiesAlone()
    {
        Appearance.Fields.Where(f => f.On).Select(f => f.Name).ShouldBe(
            ["FaceMorph", "FaceParts", "TintLayers", "TextureLighting", "Height", "Weight", "OppositeSexAnimations", "HeadParts", "HairColor", "HeadTexture", "WornArmor"]);
        Appearance.Fields.Select(f => f.Name).ShouldContain("Race");
        Appearance.Fields.Select(f => f.Name).ShouldNotContain("EditorID");

        NpcAppearanceChecks.FieldFailures(Appearance, Npc("Face"), () => new Npc(FormKey.Factory("000900:Patch.esp"), SkyrimRelease.SkyrimSE)).ShouldBeEmpty();
    }

    [Fact]
    public void MergingReachesEveryAppearanceRecordAndNoOther()
    {
        var reached = NpcAppearanceChecks.Walk(Appearance, Npc("Face"), _read.EnumerateMajorRecords().ToDictionary(r => r.FormKey));

        reached.Select(r => r.EditorID).Order(StringComparer.Ordinal).ShouldBe(
            ["Addon", "AlternateTexture", "Art", "ArtTexture", "Extra", "Hair", "HeadTexture", "Part", "PartTexture", "Skin", "SkinTexture", "SwapTexture", "Swaps"]);
        reached.Where(r => !Appearance.Reached.Any(t => t.IsInstanceOfType(r))).ShouldBeEmpty();
    }

    [Fact]
    public void FaceGenFilesAreUnderTheDefiningPluginByLocalId() =>
        Appearance.FaceGenFiles(FormKey.Factory("000D62:Face.esp")).ShouldBe(
            ["meshes/actors/character/facegendata/facegeom/Face.esp/00000D62.nif", "textures/actors/character/facegendata/facetint/Face.esp/00000D62.dds"]);

    [Fact]
    public void ATemplatedNpcTakesItsFaceFromItsTemplateUntilItsTemplateTraitsFlagIsOff()
    {
        var templated = Npc("Templated");
        var own = templated.DeepCopy();

        Appearance.FaceTemplate(templated).ShouldBe(Npc("Face").FormKey);
        Appearance.FaceTemplate(Npc("StatsOnly")).ShouldBeNull();
        Appearance.FaceTemplate(Npc("Face")).ShouldBeNull();
        RecordMutators.For(GameRelease.SkyrimSE).SetFlag(own, RecordFlagKind.TemplateTraits, false);
        (Appearance.FaceTemplate(own), own.Configuration.TemplateFlags).ShouldBe((null, NpcConfiguration.TemplateFlag.Stats));
    }

    public void Dispose()
    {
        _read.Dispose();
        _tree.Dispose();
    }

    private INpcGetter Npc(string editorId) => _read.Npcs.Single(n => n.EditorID == editorId);

    private static AlternateTexture Alternate(TextureSet texture)
    {
        var alternate = new AlternateTexture { Name = "a", Index = 0 };
        alternate.NewTexture.SetTo(texture);
        return alternate;
    }
}
