// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Aspects;

namespace PatchStudio.Core.Records;

/// <summary>A type of record a game has, such as armor or cells.</summary>
/// <param name="Getter">Mutagen's getter interface for it.</param>
/// <param name="Name">Its name, such as <c>Armor</c>.</param>
/// <param name="Signature">Its four-letter record signature, such as <c>ARMO</c>, when it has its own group.</param>
public sealed record RecordKind(Type Getter, string Name, string? Signature)
{
    /// <summary>Its records can carry a name.</summary>
    public bool Named => Getter.IsAssignableTo(typeof(INamedGetter));

    /// <summary>Its records can carry keywords.</summary>
    public bool Keyworded => Getter.IsAssignableTo(typeof(IKeywordedGetter));

    /// <summary>Its records have a type, such as heavy armor or a bow.</summary>
    public bool Typed => ItemTypes.On(Getter);

    /// <summary>Its records are built for races through armor addons.</summary>
    public bool Raced => ArmorRaces.On(Getter);

    /// <summary>Its records carry biped slots.</summary>
    public bool Slotted => BipedSlotMask.On(Getter);
}
