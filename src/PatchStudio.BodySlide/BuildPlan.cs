// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>What a project's BodySlide layers come to together: each file built once, as the topmost layer that chooses it has it.</summary>
/// <param name="Builds">The outfits built, by what they write; one whose files layers above all hold is left out.</param>
/// <param name="Stopped">What is chosen but cannot be built, by what it writes.</param>
/// <param name="Problems">What is wrong, by layer, lowest first.</param>
public sealed record BuildPlan(IReadOnlyList<OutfitBuild> Builds, IReadOnlyList<string> Stopped, IReadOnlyList<BuildProblem> Problems)
{
    /// <param name="data">What the modlist has.</param>
    /// <param name="layers">The enabled layers, lowest first.</param>
    /// <param name="files">The files a layer gives, as <see cref="Core.Patching.ProjectSession.FilesOf"/> tells; those it holds itself when null.</param>
    public static BuildPlan Of(BodySlideData data, IEnumerable<RulesLayer> layers, Func<RulesLayer, LayerFiles>? files = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(layers);
        var problems = new List<BuildProblem>();
        // what a layer cannot build still hides the layers below, whose outfit would not be what was asked for; null for that
        var builds = new Dictionary<string, OutfitBuild?>(StringComparer.OrdinalIgnoreCase);
        List<RulesLayer> all = [.. layers];
        foreach (var (at, layer) in all.Index())
        {
            if (layer.Settings is not OutfitChoices choices)
            {
                continue;
            }
            Tell(data, layer.Id, choices, problems);
            var above = all.Skip(at + 1).Where(l => l.Settings is not OutfitChoices).SelectMany(l => (files?.Invoke(l) ?? l.Files).List.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (output, outfit) in Chosen(data, layer.Id, choices, problems))
            {
                builds[output] = outfit is null ? null : BuildOf(data, layer.Id, choices, outfit) is { } build ? build with { Above = above } : null;
            }
        }
        return new([.. builds.Values.OfType<OutfitBuild>().Where(b => b.Files.Any()).OrderBy(b => b.Outfit.Output, StringComparer.OrdinalIgnoreCase)], [.. builds.Where(b => b.Value is null).Select(b => b.Key)], problems);
    }

    /// <summary>One outfit as a layer has it built, whatever else writes its files.</summary>
    /// <param name="data">What the modlist has.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="choices">The layer's choices, the outfit among them.</param>
    /// <param name="outfit">The outfit.</param>
    /// <returns>Null when it cannot be built.</returns>
    public static OutfitBuild? BuildOf(BodySlideData data, string layer, OutfitChoices choices, Outfit outfit)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(outfit);
        if (outfit.Mesh is null)
        {
            return null;
        }
        if (choices.Custom is null)
        {
            return data.Find(choices.Preset) is { } shape ? new(layer, outfit, shape, choices.Morphs, new Dictionary<string, bool>()) : null;
        }
        var settings = choices.Custom[outfit.Id];
        return (settings.Preset is null ? Preset.None : data.Find(settings.Preset)) is { } preset
            ? new(layer, outfit, With(preset, settings.Sliders), settings.Morphs, Zaps(outfit, settings))
            : null;
    }

    // the preset itself where nothing is set, as many outfits share it
    private static Preset With(Preset preset, IReadOnlyDictionary<string, SliderValue> sliders)
    {
        if (sliders.Count == 0)
        {
            return preset;
        }
        var all = new Dictionary<string, SliderValue>(preset.Sliders, StringComparer.Ordinal);
        foreach (var (name, value) in sliders)
        {
            all[name] = value.Over(all.GetValueOrDefault(name));
        }
        return preset with { Sliders = all };
    }

    private static void Tell(BodySlideData data, string layer, OutfitChoices choices, List<BuildProblem> problems)
    {
        var any = choices.Groups.Count > 0 || choices.Bodies.Count > 0 || choices.Outfits.Count > 0;
        if (choices.Preset is null && any)
        {
            problems.Add(new NoPreset(layer));
        }
        var presets = choices.Custom?.Values.Select(s => s.Preset) ?? (any ? [choices.Preset] : []);
        problems.AddRange(presets.OfType<PresetId>().Distinct().Where(p => data.Find(p) is null).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new PresetGone(layer, p)));
    }

    // the outfit a layer has for each output; null where it has several and none wins
    private static List<(string Output, Outfit? Outfit)> Chosen(BodySlideData data, string layer, OutfitChoices choices, List<BuildProblem> problems)
    {
        problems.AddRange(choices.Groups.Where(g => !data.Has(g)).Order(StringComparer.Ordinal).Select(g => new GroupGone(layer, g)));
        problems.AddRange(choices.Bodies.Except(data.Bodies).Order().Select(b => new BodyGone(layer, b)));
        var single = new List<Outfit>();
        var picked = choices.Custom?.Keys.ToHashSet() ?? choices.Outfits;
        foreach (var id in picked)
        {
            if (data.Find(id) is { } outfit)
            {
                single.Add(outfit);
            }
            else
            {
                problems.Add(new OutfitGone(layer, id));
            }
        }
        var chosen = new List<(string, Outfit?)>();
        foreach (var output in single.Concat(data.In(choices)).DistinctBy(o => o.Id).GroupBy(o => o.Output, StringComparer.OrdinalIgnoreCase))
        {
            var first = output.Where(o => picked.Contains(o.Id)).ToList();
            var candidates = first.Count > 0 ? first : [.. output];
            if (candidates.Count > 1)
            {
                problems.Add(new OutfitsTied(layer, output.Key, candidates));
                chosen.Add((output.Key, null));
                continue;
            }
            var outfit = candidates[0];
            if (outfit.Mesh is null)
            {
                problems.Add(new MeshGone(layer, outfit));
            }
            else if (outfit.Missing.Count > 0)
            {
                problems.Add(new SlidersGone(layer, outfit));
            }
            if (outfit is { Mesh: not null, MissingBase: not null })
            {
                problems.Add(new BaseGone(layer, outfit));
            }
            chosen.Add((output.Key, outfit));
        }
        return chosen;
    }

    // a zap the outfit has no longer is passed over; those of linked projects only BodySlide's code knows, and it passes over any other
    private static Dictionary<string, bool> Zaps(Outfit outfit, OutfitSettings settings) =>
        outfit.LinkedProjects.Count > 0 ? new(settings.Zaps, StringComparer.Ordinal) : outfit.Zaps.Where(z => settings.Zaps.ContainsKey(z.Name)).ToDictionary(z => z.Name, z => settings.Zaps[z.Name], StringComparer.Ordinal);
}
