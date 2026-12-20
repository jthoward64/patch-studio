// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4NpcAppearance : INpcAppearance
{
    public IReadOnlySet<string> TouchUps { get; } = new HashSet<string>(StringComparer.Ordinal) { "HeadParts", "FaceTintingLayers" };

    public IReadOnlyList<CopiedField> Fields { get; } = NpcFields.Table(
        typeof(Npc),
        new("FaceMorphs", On: true),
        new("Morphs", On: true),
        new("FaceTintingLayers", On: true),
        new("TextureLighting", On: true),
        new("BodyMorphRegionValues", On: true),
        new("HeightMin", On: true),
        new("HeightMax", On: true),
        new("Weight", On: true),
        new("FacialMorphIntensity", On: true),
        new("HeadParts", On: true, n => ((INpcGetter)n).HeadParts.Select(p => p.FormKey)),
        new("HairColor", On: true, n => [((INpcGetter)n).HairColor.FormKey]),
        new("FacialHairColor", On: true, n => [((INpcGetter)n).FacialHairColor.FormKey]),
        new("HeadTexture", On: true, n => [((INpcGetter)n).HeadTexture.FormKey]),
        new("Skin", On: true, n => [((INpcGetter)n).Skin.FormKey]),
        Flag("OppositeSexAnimations", on: false, RecordFlagKind.OppositeGenderAnims),
        Flag("Sex", on: false, RecordFlagKind.Female));

    public IReadOnlySet<Type> Reached { get; } = new HashSet<Type>
    {
        typeof(IHeadPartGetter), typeof(IColorRecordGetter), typeof(ITextureSetGetter), typeof(IArmorGetter), typeof(IArmorAddonGetter), typeof(IFormListGetter), typeof(IArtObjectGetter),
        typeof(IMaterialSwapGetter),
    };

    public IEnumerable<FormKey> Links(IMajorRecordGetter record) => (record switch
    {
        IHeadPartGetter part => [.. part.ExtraParts.Select(p => p.FormKey), part.TextureSet.FormKey, part.Color.FormKey, Swap(part.Model)],
        IArmorGetter armor => [.. armor.Armatures.Select(a => a.ArmorAddon.FormKey), armor.TemplateArmor.FormKey],
        IArmorAddonGetter addon =>
        [
            addon.SkinTexture?.Male?.FormKey ?? FormKey.Null, addon.SkinTexture?.Female?.FormKey ?? FormKey.Null,
            addon.TextureSwapList?.Male?.FormKey ?? FormKey.Null, addon.TextureSwapList?.Female?.FormKey ?? FormKey.Null,
            addon.ArtObject.FormKey,
            Swap(addon.WorldModel?.Male), Swap(addon.WorldModel?.Female), Swap(addon.FirstPersonModel?.Male), Swap(addon.FirstPersonModel?.Female),
        ],
        IFormListGetter list => list.Items.Select(i => i.FormKey),
        IArtObjectGetter art => [Swap(art.Model)],
        _ => [],
    }).Where(k => !k.IsNull);

    public IReadOnlyList<string> FaceGenFiles(FormKey npc)
    {
        var (plugin, id) = NpcFields.FaceGenParts(npc);
        var textures = $"textures/actors/character/facecustomization/{plugin}/{id}";
        return [$"meshes/actors/character/facegendata/facegeom/{plugin}/{id}.nif", $"{textures}_d.dds", $"{textures}_msn.dds", $"{textures}_s.dds"];
    }

    public FormKey Race(IMajorRecordGetter npc) => ((INpcGetter)npc).Race.FormKey;

    // no Traits entry in TemplateActors falls back to the default template
    public FormKey? FaceTemplate(IMajorRecordGetter npc) =>
        npc is INpcGetter n && n.UseTemplateActors.HasFlag(Npc.TemplateActorType.Traits)
            && (n.TemplateActors?.TraitTemplate.FormKeyNullable is { IsNull: false } trait ? trait : n.DefaultTemplate.FormKeyNullable) is { IsNull: false } template
            ? template
            : null;

    public (Type Npc, Type HeadPart, Type Race) FaceGetters { get; } = (typeof(INpcGetter), typeof(IHeadPartGetter), typeof(IRaceGetter));

    public IReadOnlyList<FormKey?> HeadParts(IMajorRecordGetter npc) => [.. ((INpcGetter)npc).HeadParts.Select(p => p.IsNull ? (FormKey?)null : p.FormKey)];

    public NpcAppearance.FacePart FacePart(IMajorRecordGetter headPart)
    {
        var part = (IHeadPartGetter)headPart;
        return new(
            part.EditorID, part.Type?.ToString(),
            part.Type is HeadPart.TypeEnum.Eyes or HeadPart.TypeEnum.Hair or HeadPart.TypeEnum.Face or HeadPart.TypeEnum.Eyebrows or HeadPart.TypeEnum.FacialHair,
            part.Model?.File is not null || part.Parts.Count > 0, part.Model?.File,
            [.. part.ExtraParts.Select(p => p.IsNull ? (FormKey?)null : p.FormKey)]);
    }

    public IReadOnlyList<FormKey> RaceHeadParts(IMajorRecordGetter race, MaleFemaleGender sex)
    {
        var r = (IRaceGetter)race;
        return r.Flags.HasFlag(Mutagen.Bethesda.Fallout4.Race.Flag.OverlayHeadPartList) ? [] : [.. ((sex == MaleFemaleGender.Female ? r.HeadData?.Female : r.HeadData?.Male)?.HeadParts ?? []).Select(p => p.Head.FormKey).Where(k => !k.IsNull)];
    }

    public FormKey Skin(IMajorRecordGetter npc) => ((INpcGetter)npc).Skin.FormKey;

    public MaleFemaleGender Sex(IMajorRecordGetter npc) => ((INpcGetter)npc).Flags.HasFlag(Npc.Flag.Female) ? MaleFemaleGender.Female : MaleFemaleGender.Male;

    // bodies are shaped by morphs, not by a thinnest and a heaviest mesh
    public float? Weight(IMajorRecordGetter npc) => null;

    public FormKey? RaceList(IMajorRecordGetter headPart) => headPart is IHeadPartGetter { ValidRaces.IsNull: false } part ? part.ValidRaces.FormKey : null;

    public IEnumerable<string> Files(IMajorRecordGetter record) => (record switch
    {
        IHeadPartGetter part => [Under("Meshes", part.Model?.File), .. part.Parts.Select(p => Under("Meshes", p.FileName))],
        IArmorAddonGetter addon => [.. new[] { addon.WorldModel?.Male, addon.WorldModel?.Female, addon.FirstPersonModel?.Male, addon.FirstPersonModel?.Female }.Select(m => Under("Meshes", m?.File))],
        IArtObjectGetter art => [Under("Meshes", art.Model?.File)],
        ITextureSetGetter set =>
        [
            .. new[] { set.Diffuse, set.NormalOrGloss, set.Glow, set.Height, set.Environment, set.Wrinkles, set.Multilayer, set.SmoothSpec }.Select(t => Under("Textures", t)),
            Under("Materials", set.Material),
        ],
        IMaterialSwapGetter swap => swap.Substitutions.Select(s => Under("Materials", s.ReplacementMaterial)),
        _ => [],
    }).OfType<string>();

    // the game reads these paths below their folder, whether or not they name it
    private static string? Under(string folder, string? file)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            return null;
        }
        var path = file.Replace('\\', '/').TrimStart('/');
        return $"{folder}/{(path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) ? path[(folder.Length + 1)..] : path)}";
    }

    private static FormKey Swap(IModelGetter? model) => model?.MaterialSwap.FormKey ?? FormKey.Null;

    private static CopiedFlag Flag(string name, bool on, RecordFlagKind kind) => new(name, on, kind, GameRelease.Fallout4);
}
