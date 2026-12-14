// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element holding a link to another record.</summary>
/// <param name="name">Its name as xEdit gives it.</param>
/// <param name="signature">The signature a path may name it by; null for one without.</param>
/// <param name="read">The link under its container's value; null when the record lacks it.</param>
/// <param name="target">The getter type of the records it may name.</param>
/// <param name="sets">The link an Edit sets it through; null for one no Edit sets.</param>
internal sealed class CsLinkField(string name, string? signature, Func<object, IFormLinkGetter?> read, Type target, RecordLink? sets = null) : CsField(name, signature, read)
{
    private const string Null = "NULL - Null Reference [00000000]";

    public Type TargetType => target;

    public RecordLink? Sets => sets;

    /// <summary>The linked record's short name, as xEdit's edit value of a form ID gives it.</summary>
    public override string Text(object value, CsRecord record) =>
        Form(value).IsNull ? Null : Target(value, record)?.ShortName ?? "";

    public CsRecord? Target(object value, CsRecord record) => Form(value).IsNull ? null : record.Links.Record(Form(value), target);

    public string? EditorId(object value, CsRecord record) => Form(value).IsNull ? null : record.Links.EditorId(Form(value), target);

    private static FormKey Form(object value) => ((IFormLinkGetter)value).FormKey;
}
