// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Projects;

/// <summary>What made a generated layer, whose content is what the run gave and never changes but by running again.</summary>
/// <param name="Generator">What ran: a Recipe run type's ID, an importer, a Synthesis patcher.</param>
/// <param name="Version">The generator's own version when it ran.</param>
/// <param name="Settings">What it was given, by setting ID: a table's rows, any other value as text.</param>
/// <param name="Ran">When it ran.</param>
public sealed record LayerRun(string Generator, string Version, IReadOnlyDictionary<string, object> Settings, DateTimeOffset Ran)
{
    /// <summary>What the run read, kept with its content; none for a run that records nothing.</summary>
    public RunInputs Inputs { get; init; } = RunInputs.None;

    /// <summary>Whether it ran on every record of the types its generator suggests for, so running it again asks the load order for them afresh.</summary>
    public bool AllRecords { get; init; }

    /// <summary>Trait groups the run did not follow on into (<see cref="Patching.SuggestionAsk.Unfollow"/>).</summary>
    public IReadOnlySet<string> Unfollowed { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Names the files it built into the exported mod, for a layer that has them there; null for any other.</summary>
    public string? Built => Settings.GetValueOrDefault(BuiltSetting) as string;

    /// <summary>The setting <see cref="Built"/> is kept in.</summary>
    public const string BuiltSetting = "built";

    /// <summary>The setting naming the project's plugin, for a run whose files work with a plugin of that name alone.</summary>
    public const string PluginSetting = "plugin";

    /// <summary>The version PatchStudio's own importers run at.</summary>
    public static string ImporterVersion { get; } = typeof(LayerRun).Assembly.GetName().Version?.ToString() ?? "0";

    /// <summary>A run of one of PatchStudio's own importers, now, at this version.</summary>
    /// <param name="generator">The importer, such as <c>import:plugin</c>.</param>
    /// <param name="settings">What it was given.</param>
    public static LayerRun Imported(string generator, IReadOnlyDictionary<string, object> settings) =>
        new(generator, ImporterVersion, settings, DateTimeOffset.Now);

    /// <summary>Settings as a run keeps them: a table's rows as they are, a switch as <c>true</c> or <c>false</c>, a number in full, anything else
    /// as its text.</summary>
    public static IReadOnlyDictionary<string, object> Kept(IReadOnlyDictionary<string, object> values) =>
        values.ToDictionary(v => v.Key, v => v.Value switch
        {
            IReadOnlyList<TableRow> rows => (object)rows,
            bool on => on ? "true" : "false",
            double number => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            var other => other.ToString() ?? "",
        }, StringComparer.Ordinal);

    /// <inheritdoc/>
    public bool Equals(LayerRun? other) =>
        other is not null && Generator == other.Generator && Version == other.Version && Ran == other.Ran && AllRecords == other.AllRecords
        && Inputs.SameAs(other.Inputs) && Unfollowed.SetEquals(other.Unfollowed)
        && Settings.Count == other.Settings.Count && Settings.All(s => other.Settings.TryGetValue(s.Key, out var value) && SameValue(s.Value, value));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Generator, Version, Ran, Settings.Count);

    private static bool SameValue(object first, object second) => (first, second) switch
    {
        (IReadOnlyList<TableRow> a, IReadOnlyList<TableRow> b) => a.Count == b.Count && a.Zip(b).All(p => p.First.Cells.SequenceEqual(p.Second.Cells)),
        _ => Equals(first, second),
    };
}
