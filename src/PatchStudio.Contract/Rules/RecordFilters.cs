// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Rules;

/// <summary>The record is of a type, as <see cref="IRecordContext.RecordType"/> names it.</summary>
public sealed record RecordTypeIs(string RecordType) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => record.RecordType == RecordType;

    internal override int Cost() => FilterCost.Identity;
}

/// <summary>The record is this form.</summary>
public sealed record FormIs(FormKey Form) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => record.FormKey == Form;

    internal override int Cost() => FilterCost.Identity;
}

/// <summary>The record is defined by a plugin, named by file name; overrides of it in other plugins do not count.</summary>
/// <param name="Plugin">The plugin's file name.</param>
/// <param name="Case">How the name compares.</param>
public sealed record DefinedIn(string Plugin, TextCase Case) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => AsciiText.Equal(record.FormKey.ModKey.FileName.String, Plugin, Case);

    internal override int Cost() => FilterCost.Lookup;
}

/// <summary>The winning record is marked deleted.</summary>
public sealed record IsDeleted : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => static record => record.Record.IsDeleted;

    internal override int Cost() => FilterCost.Identity;
}
