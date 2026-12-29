// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Frozen;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A program outside PatchStudio, a Synthesis patcher among them, run again whole.</summary>
/// <param name="kind">What kind it is.</param>
/// <param name="tools">What the host knows of a run's program; null, or a null answer, leaves the run at its own version with nothing superseded.</param>
public sealed class ToolGenerator(GeneratorKind kind, Func<LayerRun, ILayerTool?>? tools = null) : IGenerator
{
    private const string Prefix = "tool:";

    // the ids runs are stored under
    private static readonly FrozenDictionary<ToolKind, string> Ids = new Dictionary<ToolKind, string>
    {
        [ToolKind.DynDolod] = "dyndolod",
        [ToolKind.GrassCache] = "fasterngio",
        [ToolKind.XLodGen] = "xlodgen",
        [ToolKind.EasyLodF4] = "easylodf4",
        [ToolKind.Lodlite] = "lodlite",
        [ToolKind.Pandora] = "pandora",
        [ToolKind.PgPatcher] = "pgpatcher",
        [ToolKind.BodySlide] = "bodyslide",
        [ToolKind.LipGenerator] = "lipgenerator",
        [ToolKind.XVaSynth] = "xvasynth",
        [ToolKind.Custom] = "custom",
        [ToolKind.Previsibine] = "previsibine",
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, ToolKind> Kinds = Ids.ToFrozenDictionary(i => Prefix + i.Value, i => i.Key, StringComparer.Ordinal);

    public GeneratorKind Kind => kind;

    public bool Reruns => true;

    /// <summary>The generator a tool's runs are named by.</summary>
    /// <param name="tool">The tool.</param>
    public static string Of(ToolKind tool) => Prefix + Ids[tool];

    /// <summary>The tool that made runs named so; null for a generator that is no tool's.</summary>
    public static ToolKind? ToolOf(string generator) => Kinds.TryGetValue(generator, out var tool) ? tool : null;

    /// <summary>Whether a tool other than a Synthesis patcher made runs named so.</summary>
    public static bool Makes(string generator) => generator.StartsWith(Prefix, StringComparison.Ordinal);

    public string? Version(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return tools?.Invoke(run)?.Version(run) ?? run.Version;
    }

    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs) => tools?.Invoke(run)?.Supersedes(run, data, runs) ?? [];
}
