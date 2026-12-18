// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>Something the user did; a project stores these, never the Edits they expand to.</summary>
public closed record ProjectAction;

/// <summary>A gesture applying a Trait, which <see cref="Patching.ProjectSession.Do"/> records as rules; never stored.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Records">The records to apply it to.</param>
/// <param name="Recipe">The Recipe whose suggestion the user accepted, if any.</param>
/// <param name="Because">The installed rule that decided the Recipe's suggestion, if one did.</param>
/// <param name="Value">What to set an <see cref="Contract.IValueTrait"/> to; null for any other Trait.</param>
public sealed record ApplyTrait(
    string Trait, IReadOnlyList<FormKey> Records, string? Recipe = null, Contract.Edits.RuleReason? Because = null, Contract.TraitValue? Value = null) : ProjectAction;

/// <summary>A gesture taking a Trait off, which <see cref="Patching.ProjectSession.Do"/> records as rules; never stored.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Records">The records to take it off.</param>
public sealed record RemoveTrait(string Trait, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <summary>A gesture taking records out of the project's rules naming them that take a keyword off, which <see cref="Patching.ProjectSession.Do"/> records as rules; never stored.</summary>
/// <param name="Keyword">The keyword.</param>
/// <param name="Records">The records.</param>
public sealed record RestoreKeyword(Contract.Edits.KeywordRef Keyword, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Rule">A rule of the project's own, such as an Edit the user made directly on one record.</param>
public sealed record AddRule(Rule Rule) : ProjectAction
{
    /// <summary>The layer holding the rule; null for a rule not yet in one. Not part of what the action does, so not compared.</summary>
    public RuleLayer? Layer { get; init; }

    /// <inheritdoc/>
    public bool Equals(AddRule? other) => other is not null && Rule.Equals(other.Rule);

    /// <inheritdoc/>
    public override int GetHashCode() => Rule.GetHashCode();

    /// <summary>Adds an Edit made directly on its record, as a rule filtered to that record.</summary>
    public AddRule(Edit edit)
        : this(Rule.For(edit))
    {
    }
}

/// <param name="Rule">A rule of the project's own taken back.</param>
public sealed record RemoveRule(Rule Rule) : ProjectAction
{
    /// <summary>Takes back an Edit made directly on its record.</summary>
    public RemoveRule(Edit edit)
        : this(Rule.For(edit))
    {
    }
}

/// <summary>Puts rules in the place of one of the project's own, keeping its place among the others.</summary>
/// <param name="Old">The rule replaced.</param>
/// <param name="New">The rules in its place, in order.</param>
public sealed record ReplaceRule(Rule Old, IReadOnlyList<Rule> New) : ProjectAction
{
    /// <inheritdoc/>
    public bool Equals(ReplaceRule? other) => other is not null && Old.Equals(other.Old) && New.SequenceEqual(other.New);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Old, New.Count);
}

/// <summary>Creates a record of the project's own, to be edited like any other; its name and other fields are rules on it.</summary>
/// <param name="RecordType">Its type, as <see cref="Contract.IRecordContext.RecordType"/> names it, such as <c>Location</c>.</param>
/// <param name="Record">Its FormKey in the project's plugin, given when it is created.</param>
/// <param name="EditorId">Its editor ID.</param>
public sealed record CreateRecord(string RecordType, FormKey Record, string EditorId) : ProjectAction;

/// <summary>Takes a record the layer creates out of it, with the layer's rules that name it alone.</summary>
/// <param name="Record">Its FormKey in the project's plugin.</param>
public sealed record RemoveRecord(FormKey Record) : ProjectAction;

/// <summary>Dismisses a suggestion: the project-wide state <see cref="Project.Dismissals"/> records, never a layer.</summary>
/// <param name="Recipe">The Recipe that suggested it.</param>
/// <param name="Trait">The suggested Trait's qualified name, no longer offered for these records.</param>
/// <param name="Records">The records it was dismissed for.</param>
public sealed record DismissSuggestion(string Recipe, string Trait, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <summary>Leaves the entries out of a layer, whichever layer is active, so its rules no longer give what they name.</summary>
/// <param name="Layer">The layer's ID.</param>
/// <param name="Entries">What to leave out.</param>
/// <param name="Unmask">Whether the entries are taken out of the mask instead.</param>
public sealed record MaskEdits(string Layer, IReadOnlyList<MaskEntry> Entries, bool Unmask = false) : ProjectAction;

/// <param name="Flag">The records' flag from now on; <see cref="FlagKind.None"/> clears it.</param>
/// <param name="Records">The records flagged.</param>
public sealed record SetFlag(FlagKind Flag, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <summary>Sets health findings aside, or takes them back.</summary>
/// <param name="Items">The acknowledgements.</param>
/// <param name="Clear">Whether they are taken back instead.</param>
public sealed record AcknowledgeFindings(IReadOnlyList<Health.Acknowledgement> Items, bool Clear = false) : ProjectAction;
