// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A Synthesis patcher, run again whole.</summary>
/// <param name="current">The version a run's patcher would run at now; null, or a null answer, leaves the run at its own.</param>
public sealed class SynthesisGenerator(Func<LayerRun, string?>? current = null) : IGenerator
{
    private const string Prefix = "synthesis:";

    public static SynthesisGenerator Instance { get; } = new();

    public GeneratorKind Kind => GeneratorKind.Synthesis;

    public bool Reruns => true;

    public bool RerunsChanged => false;

    /// <summary>The generator a patcher's runs are named by.</summary>
    /// <param name="source">Its repository or folder.</param>
    /// <param name="project">Its project file, relative to the source.</param>
    public static string Of(string? source, string project) => $"{Prefix}{source}|{project}";

    /// <summary>Whether a Synthesis patcher made runs named so.</summary>
    public static bool Makes(string generator) => generator.StartsWith(Prefix, StringComparison.Ordinal);

    public string? Version(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return current?.Invoke(run) ?? run.Version;
    }

    public IReadOnlyList<string> StillActive(LayerRun run, IModlistContext read) => [];
}
