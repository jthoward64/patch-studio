// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Puts outfits into custom BodySlide layers, as the project has them built until then.</summary>
public static class CustomOutfits
{
    /// <summary>The project with the outfits in a custom layer too; those it has already stay as they are.</summary>
    /// <param name="project">The project.</param>
    /// <param name="data">What the modlist has.</param>
    /// <param name="layer">The custom layer's ID.</param>
    /// <param name="outfits">The outfits.</param>
    public static Project Add(Project project, BodySlideData data, string layer, IEnumerable<OutfitId> outfits)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is not OutfitChoices { Custom: { } custom } choices)
        {
            return project;
        }
        var added = outfits.Where(o => !custom.ContainsKey(o)).Distinct().ToList();
        return added.Count == 0 ? project : LayerOperations.Choose(
            project, layer, choices with { Custom = new Dictionary<OutfitId, OutfitSettings>(custom.Concat(added.Select(o => KeyValuePair.Create(o, SettingsOf(project, data, o))))) });
    }

    /// <summary>How the topmost of a project's enabled BodySlide layers that has the outfit has it built; the outfit's own shape when none has.</summary>
    public static OutfitSettings SettingsOf(Project project, BodySlideData data, OutfitId outfit)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(data);
        var layers = project.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        foreach (var item in StackOrder.Layers(project.Stack).Where(l => l.Enabled).Reverse())
        {
            switch (layers.GetValueOrDefault(item.Layer)?.Settings)
            {
                case OutfitChoices { Custom: { } custom } when custom.TryGetValue(outfit, out var settings):
                    return settings;
                case OutfitChoices { Custom: null } batch when batch.Outfits.Contains(outfit) || batch.Groups.SelectMany(data.In).Any(o => o.Id == outfit):
                    return new() { Preset = batch.Preset, Morphs = batch.Morphs };
                default:
                    break;
            }
        }
        return new();
    }
}
