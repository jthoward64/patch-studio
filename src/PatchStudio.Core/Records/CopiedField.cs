// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records;

/// <summary>A field of a record that another version of it can give it, copied whole.</summary>
/// <param name="Name">Mutagen's name for the field, or for a flag the flag's.</param>
/// <param name="On">Whether it is copied unless the user unticks it.</param>
/// <param name="Links">The records the field links to that copying it takes in; null for a field copied as a value.</param>
internal class CopiedField(string Name, bool On = true, Func<IMajorRecordGetter, IEnumerable<FormKey>>? Links = null)
{
    public string Name { get; } = Name;

    public bool On { get; } = On;

    public bool Linked => Links is not null;

    public bool Differs(IMajorRecordGetter first, IMajorRecordGetter second) => Differs(FieldCopy.Differing(first, second).ToHashSet(StringComparer.Ordinal), first, second);

    /// <summary>Whether the two differ in the field, given the fields where they differ as <see cref="FieldCopy.Differing"/> gives them.</summary>
    public virtual bool Differs(IReadOnlySet<string> differing, IMajorRecordGetter first, IMajorRecordGetter second) => differing.Contains(Name);

    /// <summary>The record's value of the field, as <see cref="FieldValues.Normal"/> gives it; null when the record leaves it out.</summary>
    public virtual object? Value(IMajorRecordGetter record) => FieldValues.Normal(record.GetType().GetProperty(Name)?.GetValue(record));

    public virtual void CopyIn(IMajorRecord record, IMajorRecordGetter source) => FieldCopy.CopyIn(record, source, [Name]);

    /// <summary>The change giving a record the source's value, carried from the source as a generated layer stores it.</summary>
    public virtual Change Restore(IMajorRecordGetter source) => new CarryField(Name);

    /// <summary>The records the value of the field links to, null links left out.</summary>
    public IEnumerable<FormKey> Targets(IMajorRecordGetter record) => Links?.Invoke(record).Where(k => !k.IsNull) ?? [];
}
