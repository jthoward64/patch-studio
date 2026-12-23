// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Contract;

/// <param name="Name">What the user sees, such as the framework's name.</param>
/// <param name="Changes">The <see cref="Change"/> types <see cref="IRuntimeLayer.Expand"/> can return; Edits with others are left out.</param>
/// <param name="Stage">When the framework patches in game, which orders the layers.</param>
/// <param name="Description">What it applies and from where.</param>
/// <param name="Reads">Record types, as <see cref="IRecordContext.RecordType"/> names them, whose every record it reads to expand any one record.</param>
/// <param name="ReadsChange">Record types whose Edits from the layer can differ when the records it <paramref name="Reads"/> do; null for any type.</param>
/// <param name="Types">Record types, as <see cref="IRecordContext.RecordType"/> names them, whose records <see cref="IRuntimeLayer.Expand"/> can return Edits for; null for any type.</param>
public sealed record RuntimeLayerInfo(
    string Name, IReadOnlySet<Type> Changes, RuntimeStage Stage, string? Description = null, IReadOnlySet<string>? Reads = null, IReadOnlySet<string>? ReadsChange = null,
    IReadOnlySet<string>? Types = null);

/// <summary>Work a runtime layer is doing that the user may wait on.</summary>
/// <param name="What">What it works out, such as <c>FormList Manipulator collections</c>.</param>
/// <param name="Done">How much is done, from 0 to 1.</param>
/// <param name="Timed">Whether it can run long enough that the user is told how long it has left, read from how fast <paramref name="Done"/> rises.</param>
public sealed record RuntimeWork(string What, double Done, bool Timed = false);

/// <summary>Every record of a type as the project's Edits and the layers before one leave it.</summary>
public interface IRuntimeRecords
{
    /// <summary>Where the layer tells work it is doing over the records, then null once done.</summary>
    IProgress<RuntimeWork?> Progress { get; }

    /// <summary>Changes whenever the Edits before the layers of a record of a type the layer reads change, so what was read from <see cref="All"/> may differ.</summary>
    long Version { get; }

    /// <param name="recordType">A type the layer names in <see cref="RuntimeLayerInfo.Reads"/>.</param>
    /// <returns>The records, each handed as it is read from the list.</returns>
    IReadOnlyList<IRecordContext> All(string recordType);

    /// <summary>One record of a type the layer reads, handed as <see cref="All"/> hands it; null when there is none.</summary>
    /// <param name="form">The record.</param>
    /// <param name="recordType">A type the layer names in <see cref="RuntimeLayerInfo.Reads"/>.</param>
    IRecordContext? Record(Mutagen.Bethesda.Plugins.FormKey form, string recordType) => All(recordType).FirstOrDefault(r => r.FormKey == form);
}

/// <summary>What a runtime framework does to records from the rule files installed, as Edits.</summary>
public interface IRuntimeLayer
{
    /// <summary>Identity and description.</summary>
    RuntimeLayerInfo Info { get; }

    /// <summary>Rule lines the layer does not reproduce, by why; they are left out of <see cref="Expand"/>.</summary>
    IReadOnlyList<UnreadLines> Problems { get; }

    /// <summary>Every rule installed, each with the line it was read from.</summary>
    IReadOnlyList<Rule> Rules => [];

    /// <summary>The NPC groups the installed rules test NPCs for, once per rule testing for each.</summary>
    IEnumerable<NpcGroup> NpcGroups => NpcGroup.Filtered(Rules);

    /// <summary>Called by the host before any <see cref="Expand"/>, for a layer that reads records of other types, and again whenever it hands the
    /// layer records anew; what was read from those before no longer holds.</summary>
    /// <param name="records">The records of the types in <see cref="RuntimeLayerInfo.Reads"/>.</param>
    void Connect(IRuntimeRecords records)
    {
    }

    /// <summary>The Edits the framework makes to the record at runtime, each with the rule that decides it.</summary>
    /// <param name="record">The record as the plugins, the project's Edits and the layers of earlier <see cref="RuntimeLayerInfo.Stage"/>s leave it.</param>
    IEnumerable<RuntimeEdit> Expand(IRecordContext record);

    /// <summary><see cref="Expand"/> with what the framework may do besides, for one that rolls.</summary>
    /// <param name="record">As for <see cref="Expand"/>; what earlier layers may have done to it is its <see cref="IRecordContext.Possible"/>.</param>
    RuntimeOutcome Outcome(IRecordContext record) => new([.. Expand(record)]);

    /// <summary>What the framework multiplies every value it rolls for the stat by, on top of the range's own <see cref="StatRange.Mult"/>.</summary>
    double StatScale(NpcStat stat) => 1;

    /// <summary>Whether the layer expands the record as <paramref name="before"/>, its framework's layer over the rule files as they were, expanded it;
    /// false when it cannot tell, so the host expands it again.</summary>
    /// <param name="before">The layer this one replaces.</param>
    /// <param name="record">As for <see cref="Expand"/>.</param>
    /// <param name="expanded">What <paramref name="before"/> expanded the record to.</param>
    bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, RuntimeOutcome expanded) => false;

    /// <summary>Every rule the record matches in the order applied, including those a later rule overrides, and those that cannot be told.</summary>
    /// <param name="record">As for <see cref="Expand"/>.</param>
    IEnumerable<RuleMatch> Matches(IRecordContext record) => [];
}
