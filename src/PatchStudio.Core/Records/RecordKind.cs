// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

/// <summary>A type of record a game has, such as armor or cells.</summary>
/// <param name="Getter">Mutagen's getter interface for it.</param>
/// <param name="Name">Its name, such as <c>Armor</c>.</param>
/// <param name="Signature">Its four-letter record signature, such as <c>ARMO</c>, when it has its own group.</param>
/// <param name="Group">The getter of the abstract type whose group it shares with other types, such as globals or object mods; null when its group is its own.</param>
public sealed record RecordKind(Type Getter, string Name, string? Signature, Type? Group = null)
{
    /// <summary>Its name as words, such as <c>Leveled Item</c>.</summary>
    public string Label { get; init; } = RecordKindLabels.Of(Name);

    /// <summary>Whether it stands for every type at once, its records each of their own type.</summary>
    public bool IsAll => Name == RecordKinds.AllName;

    /// <summary>Whether patches often change records of this type, so it is offered first.</summary>
    public bool Common => CommonRecordKinds.Names.Contains(Name);

    /// <summary>The plugin's records of this type.</summary>
    /// <remarks>Mutagen casts every record of a shared group to the type asked for, so a shared group is read by its own type and filtered.</remarks>
    public IEnumerable<IMajorRecordGetter> In(IModGetter mod) =>
        Group is { } group ? mod.EnumerateMajorRecords(group).Where(Getter.IsInstanceOfType) : mod.EnumerateMajorRecords(Getter);

    /// <summary>Its records can carry a name.</summary>
    public bool Named => RecordNames.Carried(Getter);

    /// <summary>Its records carry keywords.</summary>
    public bool Keyworded => RecordKeywords.Carried(Getter);

    /// <summary>Its records have a type, such as heavy armor or a bow.</summary>
    public bool Typed => ItemTypes.On(Getter);

    /// <summary>Its records are built for races through armor addons.</summary>
    public bool Raced => ArmorRaces.On(Getter);

    /// <summary>Its records carry biped slots.</summary>
    public bool Slotted => BipedSlotMask.On(Getter);

    /// <summary>Its records are flagged playable or not.</summary>
    public bool Playable => RecordPlayable.On(Getter);
}
