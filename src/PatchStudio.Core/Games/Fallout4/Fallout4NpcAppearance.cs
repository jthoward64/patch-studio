// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4NpcAppearance : INpcAppearance
{
    public IReadOnlyList<NpcField> Fields { get; } = NpcFields.Table(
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
        Flag("OppositeSexAnimations", on: true, Npc.Flag.OppositeGenderAnims),
        new("HeadParts", On: true, n => ((INpcGetter)n).HeadParts.Select(p => p.FormKey)),
        new("HairColor", On: true, n => [((INpcGetter)n).HairColor.FormKey]),
        new("FacialHairColor", On: true, n => [((INpcGetter)n).FacialHairColor.FormKey]),
        new("HeadTexture", On: true, n => [((INpcGetter)n).HeadTexture.FormKey]),
        new("Skin", On: true, n => [((INpcGetter)n).Skin.FormKey]),
        Flag("Sex", on: false, Npc.Flag.Female));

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

    public void OwnFace(IMajorRecord npc) => ((INpc)npc).UseTemplateActors &= ~Npc.TemplateActorType.Traits;

    private static FormKey Swap(IModelGetter? model) => model?.MaterialSwap.FormKey ?? FormKey.Null;

    private static NpcFlagField Flag(string name, bool on, Npc.Flag flag) => new(
        name,
        on,
        n => ((INpcGetter)n).Flags.HasFlag(flag),
        (n, value) =>
        {
            var npc = (INpc)n;
            npc.Flags = value ? npc.Flags | flag : npc.Flags & ~flag;
        });
}
