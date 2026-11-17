// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Assets;

/// <param name="Label">Which model, such as "Female, Armor addon IronCuirassAA".</param>
/// <param name="Path">Relative to the data folder, such as <c>Meshes/armor/iron/cuirass_1.nif</c>.</param>
public sealed record ModelFile(string Label, string Path);

/// <summary>The meshes an item is drawn from: an armor's addons, or another item's model.</summary>
public static class ModelFiles
{
    /// <param name="record">The item.</param>
    /// <param name="addon">The winning version of an armor addon, if loaded.</param>
    public static IReadOnlyList<ModelFile> Of(IMajorRecordGetter record, Func<FormKey, IMajorRecordGetter?> addon) => record switch
    {
        Skyrim.IArmorGetter armor =>
        [
            .. armor.Armature.SelectMany(link => addon(link.FormKey) is Skyrim.IArmorAddonGetter a ? Addon(a.EditorID, a.WorldModel?.Male?.File.DataRelativePath.Path, a.WorldModel?.Female?.File.DataRelativePath.Path) : []),
            .. Model("Ground", armor.WorldModel?.Male?.Model?.File.DataRelativePath.Path),
        ],
        Fallout4.IArmorGetter armor =>
        [
            .. armor.Armatures.SelectMany(m => addon(m.ArmorAddon.FormKey) is Fallout4.IArmorAddonGetter a ? Addon(a.EditorID, Meshes(a.WorldModel?.Male?.File), Meshes(a.WorldModel?.Female?.File)) : []),
        ],
        Skyrim.IModeledGetter { Model.File: var file } => [.. Model("Model", file.DataRelativePath.Path)],
        Fallout4.IModeledGetter { Model.File: var file } => [.. Model("Model", Meshes(file))],
        _ => [],
    };

    // Fallout 4 model paths are relative to Meshes
    private static string? Meshes(string? file) => string.IsNullOrWhiteSpace(file) ? null : "Meshes/" + file;

    private static IEnumerable<ModelFile> Addon(string? editorId, string? male, string? female) =>
    [
        .. Model($"Male, armor addon {editorId}", male),
        .. Model($"Female, armor addon {editorId}", female),
    ];

    private static IEnumerable<ModelFile> Model(string label, string? path) =>
        string.IsNullOrWhiteSpace(path) ? [] : [new ModelFile(label, path.Replace('\\', '/'))];
}
