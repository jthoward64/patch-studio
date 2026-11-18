// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>Something the user did; a project stores these, never the Edits they expand to.</summary>
public closed record ProjectAction;

/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Records">The records it was applied to.</param>
/// <param name="Recipe">The Recipe whose suggestion the user accepted, if any.</param>
public sealed record ApplyTrait(string Trait, IReadOnlyList<FormKey> Records, string? Recipe = null) : ProjectAction;

/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Records">The records it was taken off.</param>
public sealed record RemoveTrait(string Trait, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Recipe">The Recipe's qualified name.</param>
/// <param name="Records">The records it was applied to.</param>
public sealed record ApplyRecipe(string Recipe, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Rule">A rule of the project's own, such as an Edit the user made directly on one record.</param>
public sealed record AddRule(Rule Rule) : ProjectAction
{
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

/// <summary>Creates a record of the project's own, to be edited like any other; its name and other fields are rules on it.</summary>
/// <param name="RecordType">Its type, as <see cref="Contract.IRecordContext.RecordType"/> names it, such as <c>Location</c>.</param>
/// <param name="Record">Its FormKey in the project's plugin, given when it is created.</param>
/// <param name="EditorId">Its editor ID.</param>
public sealed record CreateRecord(string RecordType, FormKey Record, string EditorId) : ProjectAction;

/// <param name="Recipe">The Recipe that suggested it.</param>
/// <param name="Trait">The suggested Trait's qualified name, no longer offered for these records.</param>
/// <param name="Records">The records it was dismissed for.</param>
public sealed record DismissSuggestion(string Recipe, string Trait, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Flag">The records' flag from now on; <see cref="FlagKind.None"/> clears it.</param>
/// <param name="Records">The records flagged.</param>
public sealed record SetFlag(FlagKind Flag, IReadOnlyList<FormKey> Records) : ProjectAction;
