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
    public static IReadOnlyList<ModelFile> Of(IMajorRecordGetter record, Func<FormKey, IMajorRecordGetter?> resolve) => record switch
    {
        Skyrim.IArmorGetter armor =>
        [
            .. armor.Armature.SelectMany(link => resolve(link.FormKey) is Skyrim.IArmorAddonGetter a
                ? Addon(a.EditorID, a.WorldModel?.Male?.File.DataRelativePath.Path, a.WorldModel?.Female?.File.DataRelativePath.Path, resolve(a.Race.FormKey) is Skyrim.IRaceGetter r ? (r.SkeletalModel?.Male?.File.DataRelativePath.Path, r.SkeletalModel?.Female?.File.DataRelativePath.Path) : default)
                : []),
            .. Model("Ground", armor.WorldModel?.Male?.Model?.File.DataRelativePath.Path),
        ],
        Fallout4.IArmorGetter armor =>
        [
            .. armor.Armatures.SelectMany(m => resolve(m.ArmorAddon.FormKey) is Fallout4.IArmorAddonGetter a
                ? Addon(a.EditorID, Meshes(a.WorldModel?.Male?.File), Meshes(a.WorldModel?.Female?.File), resolve(a.Race.FormKey) is Fallout4.IRaceGetter r ? (Meshes(r.SkeletalModel?.Male?.File), Meshes(r.SkeletalModel?.Female?.File)) : default)
                : []),
        ],
        Skyrim.IModeledGetter { Model.File: var file } => [.. Model("Model", file.DataRelativePath.Path)],
        Fallout4.IModeledGetter { Model.File: var file } => [.. Model("Model", Meshes(file))],
        _ => [],
    };

    // Fallout 4 model paths are relative to Meshes
    private static string? Meshes(string? file) => string.IsNullOrWhiteSpace(file) ? null : "Meshes/" + file;

    private static IEnumerable<ModelFile> Addon(string? editorId, string? male, string? female, (string? Male, string? Female) skeletons) =>
    [
        .. Model($"Male, armor addon {editorId}", male, skeletons.Male),
        .. Model($"Female, armor addon {editorId}", female, skeletons.Female),
    ];

    private static IEnumerable<ModelFile> Model(string label, string? path, string? skeleton = null) =>
        string.IsNullOrWhiteSpace(path) ? [] : [new ModelFile(label, path.Replace('\\', '/'), string.IsNullOrWhiteSpace(skeleton) ? null : skeleton.Replace('\\', '/'))];
}
