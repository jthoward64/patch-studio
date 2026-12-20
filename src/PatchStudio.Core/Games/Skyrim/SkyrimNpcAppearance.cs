// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Assets;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games.Skyrim;

internal sealed class SkyrimNpcAppearance : INpcAppearance
{
    public IReadOnlySet<string> TouchUps { get; } = new HashSet<string>(StringComparer.Ordinal) { "HeadParts", "TintLayers" };

    public IReadOnlyList<CopiedField> Fields { get; } = NpcFields.Table(
        typeof(Npc),
        new("FaceMorph", On: true),
        new("FaceParts", On: true),
        new("TintLayers", On: true),
        new("TextureLighting", On: true),
        new("Height", On: true),
        new("Weight", On: true),
        new("HeadParts", On: true, n => ((INpcGetter)n).HeadParts.Select(p => p.FormKey)),
        new("HairColor", On: true, n => [((INpcGetter)n).HairColor.FormKey]),
        new("HeadTexture", On: true, n => [((INpcGetter)n).HeadTexture.FormKey]),
        new("WornArmor", On: true, n => [((INpcGetter)n).WornArmor.FormKey]),
        Flag("OppositeSexAnimations", on: false, RecordFlagKind.OppositeGenderAnims),
        Flag("Sex", on: false, RecordFlagKind.Female));

    public IReadOnlySet<Type> Reached { get; } = new HashSet<Type>
    {
        typeof(IHeadPartGetter), typeof(IColorRecordGetter), typeof(ITextureSetGetter), typeof(IArmorGetter), typeof(IArmorAddonGetter), typeof(IFormListGetter), typeof(IArtObjectGetter),
    };

    public IEnumerable<FormKey> Links(IMajorRecordGetter record) => (record switch
    {
        IHeadPartGetter part => [.. part.ExtraParts.Select(p => p.FormKey), part.TextureSet.FormKey, part.Color.FormKey, .. Textures(part.Model)],
        IArmorGetter armor => [.. armor.Armature.Select(a => a.FormKey), armor.TemplateArmor.FormKey],
        IArmorAddonGetter addon =>
        [
            addon.SkinTexture?.Male?.FormKey ?? FormKey.Null, addon.SkinTexture?.Female?.FormKey ?? FormKey.Null,
            addon.TextureSwapList?.Male?.FormKey ?? FormKey.Null, addon.TextureSwapList?.Female?.FormKey ?? FormKey.Null,
            addon.ArtObject.FormKey,
            .. Textures(addon.WorldModel?.Male), .. Textures(addon.WorldModel?.Female),
            .. Textures(addon.FirstPersonModel?.Male), .. Textures(addon.FirstPersonModel?.Female),
        ],
        IFormListGetter list => list.Items.Select(i => i.FormKey),
        IArtObjectGetter art => Textures(art.Model),
        _ => [],
    }).Where(k => !k.IsNull);

    public IReadOnlyList<string> FaceGenFiles(FormKey npc)
    {
        var (plugin, id) = NpcFields.FaceGenParts(npc);
        return [$"meshes/actors/character/facegendata/facegeom/{plugin}/{id}.nif", $"textures/actors/character/facegendata/facetint/{plugin}/{id}.dds"];
    }

    public FormKey Race(IMajorRecordGetter npc) => ((INpcGetter)npc).Race.FormKey;

    public FormKey? FaceTemplate(IMajorRecordGetter npc) =>
        npc is INpcGetter { Template.FormKeyNullable: { IsNull: false } template } n && n.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.Traits) ? template : null;

    public (Type Npc, Type HeadPart, Type Race) FaceGetters { get; } = (typeof(INpcGetter), typeof(IHeadPartGetter), typeof(IRaceGetter));

    public IReadOnlyList<FormKey?> HeadParts(IMajorRecordGetter npc) => [.. ((INpcGetter)npc).HeadParts.Select(p => p.IsNull ? (FormKey?)null : p.FormKey)];

    public NpcAppearance.FacePart FacePart(IMajorRecordGetter headPart)
    {
        var part = (IHeadPartGetter)headPart;
        return new(
            part.EditorID, part.Type?.ToString(),
            part.Type is HeadPart.TypeEnum.Eyes or HeadPart.TypeEnum.Hair or HeadPart.TypeEnum.Face or HeadPart.TypeEnum.Eyebrows or HeadPart.TypeEnum.FacialHair,
            part.Model?.File is not null || part.Parts.Count > 0, part.Model?.File.DataRelativePath.Path,
            [.. part.ExtraParts.Select(p => p.IsNull ? (FormKey?)null : p.FormKey)]);
    }

    public IReadOnlyList<FormKey> RaceHeadParts(IMajorRecordGetter race, MaleFemaleGender sex)
    {
        var r = (IRaceGetter)race;
        return r.Flags.HasFlag(Mutagen.Bethesda.Skyrim.Race.Flag.OverlayHeadPartList) ? [] : [.. ((sex == MaleFemaleGender.Female ? r.HeadData?.Female : r.HeadData?.Male)?.HeadParts ?? []).Select(p => p.Head.FormKey).Where(k => !k.IsNull)];
    }

    public FormKey Skin(IMajorRecordGetter npc) => ((INpcGetter)npc).WornArmor.FormKey;

    public MaleFemaleGender Sex(IMajorRecordGetter npc) => ((INpcGetter)npc).Configuration.Flags.HasFlag(NpcConfiguration.Flag.Female) ? MaleFemaleGender.Female : MaleFemaleGender.Male;

    public float? Weight(IMajorRecordGetter npc) => ((INpcGetter)npc).Weight;

    public IEnumerable<string> Files(IMajorRecordGetter record) =>
        record is IAssetLinkContainerGetter assets ? assets.EnumerateAssetLinks(AssetLinkQuery.Listed).Select(a => a.DataRelativePath.Path) : [];

    public FormKey? RaceList(IMajorRecordGetter headPart) => headPart is IHeadPartGetter { ValidRaces.IsNull: false } part ? part.ValidRaces.FormKey : null;

    private static IEnumerable<FormKey> Textures(IModelGetter? model) => model?.AlternateTextures?.Select(t => t.NewTexture.FormKey) ?? [];

    private static CopiedFlag Flag(string name, bool on, RecordFlagKind kind) => new(name, on, kind, GameRelease.SkyrimSE);
}
