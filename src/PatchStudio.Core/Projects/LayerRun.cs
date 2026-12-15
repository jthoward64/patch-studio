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
    /// <inheritdoc/>
    public bool Equals(LayerRun? other) =>
        other is not null && Generator == other.Generator && Version == other.Version && Ran == other.Ran
        && Settings.Count == other.Settings.Count && Settings.All(s => other.Settings.TryGetValue(s.Key, out var value) && SameValue(s.Value, value));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Generator, Version, Ran, Settings.Count);

    private static bool SameValue(object first, object second) => (first, second) switch
    {
        (IReadOnlyList<TableRow> a, IReadOnlyList<TableRow> b) => a.Count == b.Count && a.Zip(b).All(p => p.First.Cells.SequenceEqual(p.Second.Cells)),
        _ => Equals(first, second),
    };
}
