// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Drawing;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.Games;

/// <summary>Fallout 4's NPC appearance table on an NPC read from a plugin.</summary>
public sealed class Fallout4NpcAppearanceTests : IDisposable
{
    private static readonly INpcAppearance Appearance = KnownGames.For(GameRelease.Fallout4).NpcAppearance;

    private readonly TempTree _tree = new();

    private readonly IFallout4ModDisposableGetter _read;

    public Fallout4NpcAppearanceTests()
    {
        var mod = new Fallout4Mod(ModKey.FromFileName("Face.esp"), Fallout4Release.Fallout4);
        var headTexture = mod.TextureSets.AddNew("HeadTexture");
        var partTexture = mod.TextureSets.AddNew("PartTexture");
        var skinTexture = mod.TextureSets.AddNew("SkinTexture");
        var swapTexture = mod.TextureSets.AddNew("SwapTexture");
        mod.TextureSets.AddNew("Unlinked");
        var hair = mod.Colors.AddNew("Hair");
        var beard = mod.Colors.AddNew("Beard");
        var partSwap = mod.MaterialSwaps.AddNew("PartSwap");
        var addonSwap = mod.MaterialSwaps.AddNew("AddonSwap");
        var artSwap = mod.MaterialSwaps.AddNew("ArtSwap");
        var swaps = mod.FormLists.AddNew("Swaps");
        swaps.Items.Add(swapTexture);
        var art = mod.ArtObjects.AddNew("Art");
        art.Model = Swapped("art.nif", artSwap);
        var extra = mod.HeadParts.AddNew("Extra");
        var part = mod.HeadParts.AddNew("Part");
        part.ExtraParts.Add(extra);
        part.TextureSet.SetTo(partTexture);
        part.Color.SetTo(hair);
        part.Model = Swapped("part.nif", partSwap);
        var addon = mod.ArmorAddons.AddNew("Addon");
        addon.SkinTexture = new GenderedItem<IFormLinkNullableGetter<ITextureSetGetter>>(new FormLinkNullable<ITextureSetGetter>(), skinTexture.ToNullableLink());
        addon.TextureSwapList = new GenderedItem<IFormLinkNullableGetter<IFormListGetter>>(new FormLinkNullable<IFormListGetter>(), swaps.ToNullableLink());
        addon.WorldModel = new GenderedItem<Model?>(null, Swapped("body.nif", addonSwap));
        addon.ArtObject.SetTo(art);
        var skin = mod.Armors.AddNew("Skin");
        var armature = new ArmorAddonModel();
        armature.ArmorAddon.SetTo(addon);
        skin.Armatures.Add(armature);
        var npc = mod.Npcs.AddNew("Face");
        npc.FaceMorphs.Add(new NpcFaceMorph { Index = 1, Position = new P3Float(1, 2, 3) });
        npc.Morphs.Add(new NpcMorph { Key = 5, Value = 0.5f });
        npc.FaceTintingLayers.Add(new NpcFaceTintingLayer { Index = 2, Value = 0.5f, Color = Color.FromArgb(255, 200, 100, 50) });
        npc.TextureLighting = Color.FromArgb(255, 10, 20, 30);
        npc.BodyMorphRegionValues = new NpcBodyMorphRegionValues { Head = 0.3f };
        npc.HeightMin = 1.1f;
        npc.HeightMax = 1.2f;
        npc.Weight = new NpcWeight { Thin = 0.2f, Muscular = 0.3f, Fat = 0.5f };
        npc.FacialMorphIntensity = 0.7f;
        npc.Flags = Mutagen.Bethesda.Fallout4.Npc.Flag.OppositeGenderAnims | Mutagen.Bethesda.Fallout4.Npc.Flag.Female;
        npc.HeadParts.Add(part);
        npc.HairColor.SetTo(hair);
        npc.FacialHairColor.SetTo(beard);
        npc.HeadTexture.SetTo(headTexture);
        npc.Skin.SetTo(skin);
        var templated = mod.Npcs.AddNew("Templated");
        templated.UseTemplateActors = Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Traits | Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Stats;
        templated.TemplateActors = new TemplateActors();
        templated.TemplateActors.TraitTemplate.SetTo(npc);
        templated.DefaultTemplate.SetTo(OtherNpc(mod));
        var byDefault = mod.Npcs.AddNew("ByDefault");
        byDefault.UseTemplateActors = Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Traits;
        byDefault.DefaultTemplate.SetTo(npc);
        var statsOnly = mod.Npcs.AddNew("StatsOnly");
        statsOnly.UseTemplateActors = Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Stats;
        statsOnly.DefaultTemplate.SetTo(npc);
        var path = _tree.File("Face.esp");
        mod.WriteToBinary(path, new BinaryWriteParameters { MastersListContent = MastersListContentOption.NoCheck });
        _read = Fallout4Mod.Create(Fallout4Release.Fallout4).FromPath(path).Construct();
    }

    [Fact]
    public void EveryFieldReadsAndCopiesAlone()
    {
        Appearance.Fields.Where(f => f.On).Select(f => f.Name).ShouldBe(
        [
            "FaceMorphs", "Morphs", "FaceTintingLayers", "TextureLighting", "BodyMorphRegionValues", "HeightMin", "HeightMax", "Weight", "FacialMorphIntensity",
            "OppositeSexAnimations", "HeadParts", "HairColor", "FacialHairColor", "HeadTexture", "Skin",
        ]);
        Appearance.Fields.Select(f => f.Name).ShouldContain("Race");

        NpcAppearanceChecks.FieldFailures(Appearance, Npc("Face"), () => new Mutagen.Bethesda.Fallout4.Npc(FormKey.Factory("000900:Patch.esp"), Fallout4Release.Fallout4)).ShouldBeEmpty();
    }

    [Fact]
    public void MergingReachesEveryAppearanceRecordAndNoOther()
    {
        var reached = NpcAppearanceChecks.Walk(Appearance, Npc("Face"), _read.EnumerateMajorRecords().ToDictionary(r => r.FormKey));

        reached.Select(r => r.EditorID).Order(StringComparer.Ordinal).ShouldBe(
            ["Addon", "AddonSwap", "Art", "ArtSwap", "Beard", "Extra", "Hair", "HeadTexture", "Part", "PartSwap", "PartTexture", "Skin", "SkinTexture", "SwapTexture", "Swaps"]);
        reached.Where(r => !Appearance.Reached.Any(t => t.IsInstanceOfType(r))).ShouldBeEmpty();
    }

    [Fact]
    public void FaceGenFilesAreUnderTheDefiningPluginByLocalId() =>
        Appearance.FaceGenFiles(FormKey.Factory("002F1E:Fallout4.esm")).ShouldBe(
        [
            "meshes/actors/character/facegendata/facegeom/Fallout4.esm/00002F1E.nif",
            "textures/actors/character/facecustomization/Fallout4.esm/00002F1E_d.dds",
            "textures/actors/character/facecustomization/Fallout4.esm/00002F1E_msn.dds",
            "textures/actors/character/facecustomization/Fallout4.esm/00002F1E_s.dds",
        ]);

    [Fact]
    public void ATemplatedNpcTakesItsFaceFromItsTraitTemplateOrElseItsDefaultUntilItsTemplateTraitsFlagIsOff()
    {
        var own = Npc("Templated").DeepCopy();

        Appearance.FaceTemplate(Npc("Templated")).ShouldBe(Npc("Face").FormKey);
        Appearance.FaceTemplate(Npc("ByDefault")).ShouldBe(Npc("Face").FormKey);
        Appearance.FaceTemplate(Npc("StatsOnly")).ShouldBeNull();
        Appearance.FaceTemplate(Npc("Face")).ShouldBeNull();
        RecordMutators.For(GameRelease.Fallout4).SetFlag(own, RecordFlagKind.TemplateTraits, false);
        (Appearance.FaceTemplate(own), own.UseTemplateActors).ShouldBe((null, Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Stats));
    }

    public void Dispose()
    {
        _read.Dispose();
        _tree.Dispose();
    }

    private INpcGetter Npc(string editorId) => _read.Npcs.Single(n => n.EditorID == editorId);

    private static Mutagen.Bethesda.Fallout4.Npc OtherNpc(Fallout4Mod mod) => mod.Npcs.AddNew("Other");

    private static Model Swapped(string file, MaterialSwap swap)
    {
        var model = new Model { File = file };
        model.MaterialSwap.SetTo(swap);
        return model;
    }
}
