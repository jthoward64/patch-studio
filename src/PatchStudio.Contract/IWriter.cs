// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Id">Stable identifier, stored in projects' format choices.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What the writer produces.</param>
/// <param name="OneFile">It writes every Edit into one file, so an export hands it them all at once, not a group and plugin at a time.</param>
/// <param name="CreatesRecords">It can create records the project made, so it is handed Edits on them and Edits naming them.</param>
public sealed record WriterInfo(string Id, string DisplayName, string? Description = null, bool OneFile = false, bool CreatesRecords = false);

/// <summary>Expresses Edits in one output format.</summary>
public interface IWriter
{
    /// <summary>Identity and description.</summary>
    WriterInfo Info { get; }

    /// <summary>Whether the format can express the Edit on that record.</summary>
    bool CanExpress(Edit edit, IRecordContext target);

    /// <summary>The filter the framework applies once it reads the rule as this format writes it, so the records it finds in game can be checked.</summary>
    /// <returns>Null when the format cannot write the rule as one.</returns>
    Rules.RuleFilter? AsRead(WrittenRule rule) => null;

    /// <summary>Writes the Edits into the output folder.</summary>
    WriteResult Write(WriteRequest request);
}

/// <param name="Edits">Only Edits the writer said it can express.</param>
/// <param name="Records">The records the Edits target, as the load order leaves them.</param>
/// <param name="Modlist">The modlist exported from.</param>
/// <param name="OutputDirectory">The folder the files go in, laid out like the data folder.</param>
/// <param name="Name">Base name for the files written, such as the plugin's.</param>
/// <param name="Group">The group of every Edit, as <see cref="TraitInfo.Group"/> names them; null when the Edits span groups.</param>
/// <param name="Plugin">The plugin defining every record the Edits target; null when they span plugins.</param>
/// <param name="Rules">Rules to write as rules, only those the writer said it can write; with them the Edits may be empty.</param>
public sealed record WriteRequest(
    IReadOnlyList<Edit> Edits, IReadOnlyDictionary<Mutagen.Bethesda.Plugins.FormKey, IRecordContext> Records,
    IModlistContext Modlist, string OutputDirectory, string Name, string? Group = null, Mutagen.Bethesda.Plugins.ModKey? Plugin = null,
    IReadOnlyList<WrittenRule>? Rules = null);

/// <summary>A rule of the project's own to write as a rule: the changes for every record of the type the filter matches in game.</summary>
/// <param name="Filter">Which records, as the game leaves them once plugins load.</param>
/// <param name="RecordType">The one record type it is limited to, as <see cref="IRecordContext.RecordType"/> names it.</param>
/// <param name="Changes">What it does to each, the same on all.</param>
public sealed record WrittenRule(Rules.RuleFilter Filter, string RecordType, IReadOnlyList<Change> Changes)
{
    /// <inheritdoc/>
    public bool Equals(WrittenRule? other) => other is not null && Filter.Equals(other.Filter) && RecordType == other.RecordType && Changes.SequenceEqual(other.Changes);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Filter, RecordType, Changes.Count);
}

/// <param name="Files">Paths written, relative to the output folder.</param>
/// <param name="Problems">Edits not written and why.</param>
public sealed record WriteResult(IReadOnlyList<string> Files, IReadOnlyList<Problem> Problems);
