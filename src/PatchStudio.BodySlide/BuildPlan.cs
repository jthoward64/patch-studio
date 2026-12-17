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
            if (layer.Outfits is not { } choices)
            {
                continue;
            }
            var preset = PresetOf(data, layer.Id, choices, problems);
            var above = all.Skip(at + 1).Where(l => l.Outfits is null).SelectMany(l => (files?.Invoke(l) ?? l.Files).List.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (output, outfit) in Chosen(data, layer.Id, choices, problems))
            {
                builds[output] = outfit is { Mesh: not null } && preset is not null
                    ? new OutfitBuild(layer.Id, outfit, preset, choices.Morphs, Zaps(outfit, choices)) { Above = above }
                    : null;
            }
        }
        return new([.. builds.Values.OfType<OutfitBuild>().Where(b => b.Files.Any()).OrderBy(b => b.Outfit.Output, StringComparer.OrdinalIgnoreCase)], [.. builds.Where(b => b.Value is null).Select(b => b.Key)], problems);
    }

    private static Preset? PresetOf(BodySlideData data, string layer, OutfitChoices choices, List<BuildProblem> problems)
    {
        var preset = choices.Preset is { } chosen ? data.Presets.FirstOrDefault(p => p.Id == chosen) : null;
        if (preset is null && (choices.Groups.Count > 0 || choices.Outfits.Count > 0))
        {
            problems.Add(choices.Preset is { } gone ? new PresetGone(layer, gone) : new NoPreset(layer));
        }
        return preset;
    }

    // the outfit a layer has for each output; null where it has several and none wins
    private static List<(string Output, Outfit? Outfit)> Chosen(BodySlideData data, string layer, OutfitChoices choices, List<BuildProblem> problems)
    {
        problems.AddRange(choices.Groups.Where(g => !data.Has(g)).Order(StringComparer.Ordinal).Select(g => new GroupGone(layer, g)));
        var single = new List<Outfit>();
        foreach (var id in choices.Outfits)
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
        foreach (var output in single.Concat(choices.Groups.SelectMany(data.In)).DistinctBy(o => o.Id).GroupBy(o => o.Output, StringComparer.OrdinalIgnoreCase))
        {
            var first = output.Where(o => choices.Outfits.Contains(o.Id)).ToList();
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
            chosen.Add((output.Key, outfit));
        }
        return chosen;
    }

    // a zap the outfit has no longer is passed over
    private static Dictionary<string, bool> Zaps(Outfit outfit, OutfitChoices choices) =>
        choices.Zaps.TryGetValue(outfit.Id, out var set)
            ? outfit.Zaps.Where(z => set.ContainsKey(z.Name)).ToDictionary(z => z.Name, z => set[z.Name], StringComparer.Ordinal)
            : [];
}
