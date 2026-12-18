// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games;

/// <summary>A field of an NPC that a face mod's version can give it, copied whole.</summary>
/// <param name="Name">Mutagen's name for the field, or for a flag the flag's.</param>
/// <param name="On">Whether it is copied unless the user unticks it.</param>
/// <param name="Links">The appearance records the field links to, which merging takes in; null for a field copied as a value.</param>
internal class NpcField(string Name, bool On, Func<IMajorRecordGetter, IEnumerable<FormKey>>? Links = null)
{
    public string Name { get; } = Name;

    public bool On { get; } = On;

    public bool Linked => Links is not null;

    public bool Differs(IMajorRecordGetter first, IMajorRecordGetter second) => Differs(FieldCopy.Differing(first, second).ToHashSet(StringComparer.Ordinal), first, second);

    /// <summary>Whether the two differ in the field, given the fields where they differ as <see cref="FieldCopy.Differing"/> gives them.</summary>
    public virtual bool Differs(IReadOnlySet<string> differing, IMajorRecordGetter first, IMajorRecordGetter second) => differing.Contains(Name);

    public virtual void CopyIn(IMajorRecord npc, IMajorRecordGetter source) => FieldCopy.CopyIn(npc, source, [Name]);

    /// <summary>The records the NPC's value of the field links to, null links left out.</summary>
    public IEnumerable<FormKey> Targets(IMajorRecordGetter npc) => Links?.Invoke(npc).Where(k => !k.IsNull) ?? [];
}
