// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>A layer of the project: its rules and the records it creates as they stand, written by one target; made by hand, or by a run when
/// <see cref="Run"/> says which.</summary>
/// <param name="Id">Stable for the layer's life; names its file.</param>
/// <param name="Name">What the user calls it.</param>
/// <param name="Target">The ID of the writer that writes it, such as <see cref="Export.EspWriter.Id"/>.</param>
/// <param name="Rules">Its rules in order; a later rule's change to a part wins over an earlier one's.</param>
/// <param name="Created">The records it creates.</param>
public sealed record RulesLayer(string Id, string Name, string Target, IReadOnlyList<Rule> Rules, IReadOnlyList<CreateRecord> Created)
{
    /// <summary>An empty layer.</summary>
    public RulesLayer(string id, string name, string target)
        : this(id, name, target, [], [])
    {
    }

    /// <summary>What made it, for a generated layer, whose content changes only by running again; null for a layer made by hand.</summary>
    public LayerRun? Run { get; init; }

    /// <summary>The records a generated layer stores, whose fields its <see cref="Contract.Edits.CarryField"/> Edits carry; none for most layers.</summary>
    public IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> Carried { get; init; } = [];

    /// <summary>The files besides records a generated layer's run wrote, by their path in the data folder, which export writes beside the plugin; none
    /// for most layers.</summary>
    public IReadOnlyDictionary<string, byte[]> Files { get; init; } = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

    /// <summary>What the layer leaves out of what its rules do, kept through reruns.</summary>
    public IReadOnlyList<MaskEntry> Mask { get; init; } = [];

    /// <summary>The ID of the framework writer that writes it, whose framework applies it in game; null when a plugin holds it.</summary>
    public string? Framework => Target is Export.EspWriter.Id or Export.SpriggitWriter.Id ? null : Target;

    /// <inheritdoc/>
    public bool Equals(RulesLayer? other) =>
        other is not null && Id == other.Id && Name == other.Name && Target == other.Target && Rules.SequenceEqual(other.Rules) && Created.SequenceEqual(other.Created)
        && Equals(Run, other.Run) && Mask.SequenceEqual(other.Mask)
        && Carried.Count == other.Carried.Count && Carried.Zip(other.Carried).All(p => ReferenceEquals(p.First, p.Second) || p.First.Equals(p.Second))
        && Files.Count == other.Files.Count && Files.All(f => other.Files.TryGetValue(f.Key, out var bytes) && bytes.AsSpan().SequenceEqual(f.Value));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Id, Name, Target, Rules.Count, Created.Count);
}
