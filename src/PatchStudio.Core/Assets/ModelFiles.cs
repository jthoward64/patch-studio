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
    /// <param name="resolve">The winning version of an armor addon or race, if loaded.</param>
    /// <param name="wearer">The race wearing an armor: only the addons the game gives that race, on its skeleton, and no ground model.</param>
    /// <param name="covered">Biped slots other armor fills: addons in any of them are left out, as the game leaves a body part undrawn.</param>
    public static IReadOnlyList<ModelFile> Of(IMajorRecordGetter record, Func<FormKey, IMajorRecordGetter?> resolve, FormKey? wearer = null, uint covered = 0) => record switch
    {
        Skyrim.IArmorGetter armor =>
        [
            .. armor.Armature.Select(link => resolve(link.FormKey)).OfType<Skyrim.IArmorAddonGetter>()
                .Where(a => Wears(wearer, a.Race.FormKey, a.AdditionalRaces.Select(r => r.FormKey)) && ((uint)(a.BodyTemplate?.FirstPersonFlags ?? 0) & covered) == 0)
                .SelectMany(a => Addon(a.EditorID, a.WorldModel?.Male?.File.DataRelativePath.Path, a.WorldModel?.Female?.File.DataRelativePath.Path, resolve(wearer ?? a.Race.FormKey) is Skyrim.IRaceGetter r ? (r.SkeletalModel?.Male?.File.DataRelativePath.Path, r.SkeletalModel?.Female?.File.DataRelativePath.Path) : default)),
            .. wearer is null ? Model("Ground", armor.WorldModel?.Male?.Model?.File.DataRelativePath.Path) : [],
        ],
        Fallout4.IArmorGetter armor =>
        [
            .. armor.Armatures.Select(m => resolve(m.ArmorAddon.FormKey)).OfType<Fallout4.IArmorAddonGetter>()
                .Where(a => Wears(wearer, a.Race.FormKey, a.AdditionalRaces.Select(r => r.FormKey)) && ((uint)(a.BodyTemplate?.FirstPersonFlags ?? 0) & covered) == 0)
                .SelectMany(a => Addon(a.EditorID, Meshes(a.WorldModel?.Male?.File), Meshes(a.WorldModel?.Female?.File), resolve(wearer ?? a.Race.FormKey) is Fallout4.IRaceGetter r ? (Meshes(r.SkeletalModel?.Male?.File), Meshes(r.SkeletalModel?.Female?.File)) : default)),
        ],
        Skyrim.IModeledGetter { Model.File: var file } => [.. Model("Model", file.DataRelativePath.Path)],
        Fallout4.IModeledGetter { Model.File: var file } => [.. Model("Model", Meshes(file))],
        _ => [],
    };

    private static bool Wears(FormKey? wearer, FormKey race, IEnumerable<FormKey> additional) =>
        wearer is not { } w || race == w || additional.Contains(w);

    // Fallout 4 model paths are relative to Meshes
    private static string? Meshes(string? file) => string.IsNullOrWhiteSpace(file) ? null : "Meshes/" + file;

    private static IEnumerable<ModelFile> Addon(string? editorId, string? male, string? female, (string? Male, string? Female) skeletons) =>
    [
        .. Model($"Male, armor addon {editorId}", male, skeletons.Male, MaleFemaleGender.Male),
        .. Model($"Female, armor addon {editorId}", female, skeletons.Female, MaleFemaleGender.Female),
    ];

    private static IEnumerable<ModelFile> Model(string label, string? path, string? skeleton = null, MaleFemaleGender? sex = null) =>
        string.IsNullOrWhiteSpace(path) ? [] : [new ModelFile(label, path.Replace('\\', '/'), string.IsNullOrWhiteSpace(skeleton) ? null : skeleton.Replace('\\', '/'), sex)];
}
