// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Assets;

/// <summary>The meshes an item is drawn from: an armor's addons, or another item's model.</summary>
public static class ModelFiles
{
    /// <param name="record">The item.</param>
    /// <param name="resolve">The winning version of an armor addon, race or object modification, if loaded.</param>
    /// <param name="wearer">The race wearing an armor: only the addons the game gives that race, on its skeleton, and no ground model.</param>
    /// <param name="covered">Biped slots other armor fills: addons in any of them are left out, as the game leaves a body part undrawn.</param>
    public static IReadOnlyList<ModelFile> Of(IMajorRecordGetter record, Func<FormKey, IMajorRecordGetter?> resolve, FormKey? wearer = null, uint covered = 0) => record switch
    {
        Skyrim.IArmorGetter armor =>
        [
            .. armor.Armature.Select(link => resolve(link.FormKey)).OfType<Skyrim.IArmorAddonGetter>()
                .Where(a => Wears(wearer, a.Race.FormKey, a.AdditionalRaces.Select(r => r.FormKey)) && ((uint)(a.BodyTemplate?.FirstPersonFlags ?? 0) & covered) == 0)
                .SelectMany(a => Addon(a.EditorID, a.WorldModel?.Male?.File.DataRelativePath.Path, FemaleOrMale(a)?.File.DataRelativePath.Path, resolve(wearer ?? a.Race.FormKey) is Skyrim.IRaceGetter r ? (r.SkeletalModel?.Male?.File.DataRelativePath.Path, r.SkeletalModel?.Female?.File.DataRelativePath.Path) : default, (Swaps(a.WorldModel?.Male, resolve), Swaps(FemaleOrMale(a), resolve)))
                    .Select(f => f with { Race = resolve(a.Race.FormKey)?.EditorID })),
            .. wearer is null ? Model(ModelPart.Ground, armor.WorldModel?.Male?.Model?.File.DataRelativePath.Path) : [],
        ],
        Fallout4.IArmorGetter armor =>
        [
            .. DefaultTier(armor, resolve).Select(m => resolve(m.ArmorAddon.FormKey)).OfType<Fallout4.IArmorAddonGetter>()
                .Where(a => Wears(wearer, a.Race.FormKey, a.AdditionalRaces.Select(r => r.FormKey)) && ((uint)(a.BodyTemplate?.FirstPersonFlags ?? 0) & covered) == 0)
                .SelectMany(a => Addon(a.EditorID, Meshes(a.WorldModel?.Male?.File), Meshes(a.WorldModel?.Female?.File), resolve(wearer ?? a.Race.FormKey) is Fallout4.IRaceGetter r ? (Meshes(r.SkeletalModel?.Male?.File), Meshes(r.SkeletalModel?.Female?.File)) : default, (Swaps(a.WorldModel?.Male, resolve), Swaps(a.WorldModel?.Female, resolve)))
                    .Select(f => f with { Race = resolve(a.Race.FormKey)?.EditorID }))
                .Select(f => f with { Attachments = DefaultModMeshes(armor, resolve) }),
        ],
        Skyrim.IModeledGetter { Model.File: var file } => [.. Model(ModelPart.Model, file.DataRelativePath.Path)],
        Fallout4.IModeledGetter { Model.File: var file } => [.. Model(ModelPart.Model, Meshes(file))],
        _ => [],
    };

    /// <summary>Every mesh an item is drawn from, those the game gives the wearer marked <see cref="ModelFile.Worn"/> and listed first.</summary>
    /// <param name="record">The item.</param>
    /// <param name="resolve">The winning version of an armor addon, race or object modification, if loaded.</param>
    /// <param name="wearer">The race wearing it; with none, the meshes in the record's order.</param>
    public static IReadOnlyList<ModelFile> WornFirst(IMajorRecordGetter record, Func<FormKey, IMajorRecordGetter?> resolve, FormKey? wearer)
    {
        var all = Of(record, resolve);
        if (wearer is null)
        {
            return all;
        }
        var worn = Of(record, resolve, wearer).Select(f => (f.Addon, f.Sex, f.Path)).ToHashSet();
        return [.. all.Select(f => worn.Contains((f.Addon, f.Sex, f.Path)) ? f with { Worn = true } : f).OrderBy(f => !f.Worn)];
    }

    /// <returns>Whether an addon gives men and women different models; a man's model alone is listed for women too, as they wear it; one with a woman's alone draws nothing on men.</returns>
    /// <param name="files">An item's meshes.</param>
    public static bool SexesDiffer(IEnumerable<ModelFile> files) =>
        files.Where(f => f is { Part: ModelPart.Addon, Sex: not null }).GroupBy(f => f.Addon, StringComparer.Ordinal).Any(addon =>
        {
            var (male, female) = (Paths(addon, MaleFemaleGender.Male), Paths(addon, MaleFemaleGender.Female));
            return male.Count > 0 && female.Count > 0 && !male.SetEquals(female);
        });

    private static HashSet<string> Paths(IEnumerable<ModelFile> files, MaleFemaleGender sex) =>
        files.Where(f => f.Sex == sex).Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>A race's male and female skeletons, relative to the data folder.</summary>
    /// <param name="race">The race.</param>
    public static IEnumerable<string> SkeletonsOf(IMajorRecordGetter race) =>
        (race switch
        {
            Skyrim.IRaceGetter r => new[] { r.SkeletalModel?.Male?.File.DataRelativePath.Path, r.SkeletalModel?.Female?.File.DataRelativePath.Path },
            Fallout4.IRaceGetter r => [Meshes(r.SkeletalModel?.Male?.File), Meshes(r.SkeletalModel?.Female?.File)],
            _ => [],
        }).OfType<string>().Where(p => p.Length > 0).Select(p => p.Replace('\\', '/'));

    // the meshes of the mods an armor's default object template builds it from, as power armor pieces are built
    private static List<string> DefaultModMeshes(Fallout4.IArmorGetter armor, Func<FormKey, IMajorRecordGetter?> resolve) =>
        [.. DefaultMods(armor, resolve).Select(m => Meshes(m.Model?.File)).OfType<string>().Select(p => p.Replace('\\', '/'))];

    // the armatures of the tier an armor is drawn at by default, as light, sturdy and heavy pieces pick one by index; all when none has it
    private static IReadOnlyList<Fallout4.IArmorAddonModelGetter> DefaultTier(Fallout4.IArmorGetter armor, Func<FormKey, IMajorRecordGetter?> resolve)
    {
        var index = DefaultMods(armor, resolve).OfType<Fallout4.IArmorModificationGetter>()
            .SelectMany(m => m.Properties)
            .OfType<Fallout4.IObjectModIntPropertyGetter<Fallout4.Armor.Property>>()
            .Where(p => p.Property == Fallout4.Armor.Property.AddonIndex)
            .Select(p => (ushort?)p.Value)
            .LastOrDefault() ?? armor.BaseAddonIndex;
        List<Fallout4.IArmorAddonModelGetter> tier = [.. armor.Armatures.Where(m => m.AddonIndex == index)];
        return tier.Count > 0 ? tier : armor.Armatures;
    }

    // the mods an armor's default object template builds it from, includes after the mod that includes them
    private static List<Fallout4.IAObjectModificationGetter> DefaultMods(Fallout4.IArmorGetter armor, Func<FormKey, IMajorRecordGetter?> resolve)
    {
        var templates = armor.ObjectTemplates ?? [];
        if ((templates.FirstOrDefault(t => t.Default) ?? (templates.Count > 0 ? templates[0] : null)) is not { } template)
        {
            return [];
        }
        var seen = new HashSet<FormKey>();
        var mods = new List<Fallout4.IAObjectModificationGetter>();
        void Add(FormKey key)
        {
            if (!seen.Add(key) || resolve(key) is not Fallout4.IAObjectModificationGetter mod)
            {
                return;
            }
            mods.Add(mod);
            foreach (var include in mod.Includes.Where(i => !i.Optional))
            {
                Add(include.Mod.FormKey);
            }
        }
        foreach (var include in template.Includes)
        {
            Add(include.Mod.FormKey);
        }
        return mods;
    }

    private static bool Wears(FormKey? wearer, FormKey race, IEnumerable<FormKey> additional) =>
        wearer is not { } w || race == w || additional.Contains(w);

    // Fallout 4 model paths are relative to Meshes, though some name it too
    private static string? Meshes(string? file)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            return null;
        }
        var path = file.Replace('\\', '/').TrimStart('/');
        return "Meshes/" + (path.StartsWith("meshes/", StringComparison.OrdinalIgnoreCase) ? path["meshes/".Length..] : path);
    }

    private static IEnumerable<ModelFile> Addon(string? editorId, string? male, string? female, (string? Male, string? Female) skeletons, (IReadOnlyList<ShapeSwap> Male, IReadOnlyList<ShapeSwap> Female) swaps) =>
    [
        .. Model(ModelPart.Addon, male, skeletons.Male, MaleFemaleGender.Male).Select(f => f with { Addon = editorId, Swaps = swaps.Male }),
        .. Model(ModelPart.Addon, female, skeletons.Female, MaleFemaleGender.Female).Select(f => f with { Addon = editorId, Swaps = swaps.Female }),
    ];

    // a woman wears the man's model where an addon has none of hers, as the Creation Kit documents; a man has no such fallback
    private static Skyrim.IModelGetter? FemaleOrMale(Skyrim.IArmorAddonGetter addon) =>
        string.IsNullOrEmpty(addon.WorldModel?.Female?.File.DataRelativePath.Path) ? addon.WorldModel?.Male : addon.WorldModel?.Female;

    // a Skyrim model's alternate textures, each shape given a texture set's textures in the mesh's slot order
    private static IReadOnlyList<ShapeSwap> Swaps(Skyrim.IModelGetter? model, Func<FormKey, IMajorRecordGetter?> resolve) =>
    [
        .. (model?.AlternateTextures ?? []).Select(t => resolve(t.NewTexture.FormKey) is Skyrim.ITextureSetGetter set ? new ShapeSwap(t.Name, null, Slots(set), null) : null).OfType<ShapeSwap>(),
    ];

    // a Fallout 4 model's material swap, each original material given its replacement
    private static IReadOnlyList<ShapeSwap> Swaps(Fallout4.IModelGetter? model, Func<FormKey, IMajorRecordGetter?> resolve) =>
        model is null || resolve(model.MaterialSwap.FormKey) is not Fallout4.IMaterialSwapGetter swap
            ? []
            : [.. swap.Substitutions.Where(s => !string.IsNullOrWhiteSpace(s.OriginalMaterial) && !string.IsNullOrWhiteSpace(s.ReplacementMaterial)).Select(s => new ShapeSwap(null, s.OriginalMaterial, null, s.ReplacementMaterial))];

    // a texture set's textures in the order a mesh's shader lists them: colour, normal, glow, height, environment, environment mask, multilayer, backlight
    private static string[] Slots(Skyrim.ITextureSetGetter set) =>
    [
        .. new[] { set.Diffuse, set.NormalOrGloss, set.GlowOrDetailMap, set.Height, set.Environment, set.EnvironmentMaskOrSubsurfaceTint, set.Multilayer, set.BacklightMaskOrSpecular }
            .Select(t => t?.DataRelativePath.Path ?? ""),
    ];

    private static IEnumerable<ModelFile> Model(ModelPart part, string? path, string? skeleton = null, MaleFemaleGender? sex = null) =>
        string.IsNullOrWhiteSpace(path) ? [] : [new ModelFile(part, path.Replace('\\', '/'), string.IsNullOrWhiteSpace(skeleton) ? null : skeleton.Replace('\\', '/'), sex)];
}
