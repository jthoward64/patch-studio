// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Rules;

/// <summary>The record is of a type, as <see cref="IRecordContext.RecordType"/> names it.</summary>
public sealed record RecordTypeIs(string RecordType) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => record.RecordType == RecordType;
}

/// <summary>The record is this form.</summary>
public sealed record FormIs(FormKey Form) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => record.FormKey == Form;
}

/// <summary>The record is defined by a plugin, named by file name; overrides of it in other plugins do not count.</summary>
/// <param name="Plugin">The plugin's file name.</param>
/// <param name="Case">How the name compares.</param>
public sealed record DefinedIn(string Plugin, TextCase Case) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => AsciiText.Equal(record.FormKey.ModKey.FileName.String, Plugin, Case);
}

/// <summary>The winning record is marked deleted.</summary>
public sealed record IsDeleted : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => record.Record.IsDeleted;
}
