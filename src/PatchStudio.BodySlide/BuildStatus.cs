// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>How the built files in the mod compare to what the project's layers have built.</summary>
/// <param name="Plan">What the layers come to.</param>
/// <param name="Todo">What is not built yet, or would come out otherwise now, with its recipe.</param>
/// <param name="Gone">The keys of built parts no layer has built any more.</param>
/// <param name="Edited">What was changed by something else since it was built; it is left as it is.</param>
public sealed record BuildStatus(BuildPlan Plan, IReadOnlyList<(OutfitBuild Build, string Recipe)> Todo, IReadOnlyList<string> Gone, IReadOnlyList<OutfitBuild> Edited)
{
    /// <param name="data">The modlist's data.</param>
    /// <param name="projects">What it has for BodySlide.</param>
    /// <param name="layers">The project's enabled layers, lowest first.</param>
    /// <param name="built">The files built so far.</param>
    /// <param name="version">What builds them, as <see cref="BodySlideProgram.Version"/> tells.</param>
    /// <param name="files">As <see cref="BuildPlan.Of"/> takes it.</param>
    public static BuildStatus Of(
        GameData data, BodySlideData projects, IEnumerable<RulesLayer> layers, BuiltMod built, string version, Func<RulesLayer, LayerFiles>? files = null)
    {
        ArgumentNullException.ThrowIfNull(built);
        List<RulesLayer> all = [.. layers];
        var plan = BuildPlan.Of(projects, all, files);
        var recipes = new OutfitRecipes(data, version);
        var (parts, states) = (built.Parts, built.States());
        BuiltState? StateOf(OutfitBuild build) => states.TryGetValue(build.Outfit.Output, out var state) ? state : null;
        var edited = plan.Builds.Where(b => StateOf(b) == BuiltState.Edited).ToList();
        var todo = plan.Builds.Where(b => StateOf(b) != BuiltState.Edited).AsParallel().AsOrdered().Select(b => (Build: b, Recipe: recipes.Of(b)))
            .Where(b => StateOf(b.Build) != BuiltState.Whole || !Current(parts[b.Build.Outfit.Output], b.Build, b.Recipe)).ToList();
        // what cannot be built now is kept as it was built last
        var wanted = plan.Builds.Select(b => b.Outfit.Output).Concat(plan.Stopped)
            .Concat(all.Where(l => l.Patching is not null).Select(l => BuiltPart.KeyOf(l.Id))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new(plan, todo, [.. parts.Keys.Where(k => !wanted.Contains(k))], edited);
    }

    private static bool Current(BuiltPart part, OutfitBuild build, string recipe) =>
        part.Recipe == recipe && part.Layer == build.Layer && part.Files.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(build.Files);
}
