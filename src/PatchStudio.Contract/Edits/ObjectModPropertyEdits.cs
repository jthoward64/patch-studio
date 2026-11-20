// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>The kind of value a Fallout 4 object mod property carries.</summary>
public enum ObjectModValueType
{
    /// <summary>A whole number.</summary>
    WholeNumber,

    /// <summary>A number.</summary>
    Number,

    /// <summary>A switch.</summary>
    Bool,

    /// <summary>One of a set of named values, by its number.</summary>
    Enum,

    /// <summary>A form with a whole number, such as a keyword or ammunition.</summary>
    FormInt,

    /// <summary>A form with a number, such as a damage type and its value.</summary>
    FormFloat,
}

/// <summary>How a Fallout 4 object mod property changes the value it targets.</summary>
public enum ObjectModFunction
{
    /// <summary>Replaces the value.</summary>
    Set,

    /// <summary>Adds to the value, or a form to a list.</summary>
    Add,

    /// <summary>Multiplies the value by one plus the number.</summary>
    MultAndAdd,

    /// <summary>Takes a form away from a list, such as a keyword.</summary>
    Remove,

    /// <summary>Ands a switch with the value.</summary>
    And,

    /// <summary>Ors a switch with the value.</summary>
    Or,
}

/// <summary>One property of a Fallout 4 object mod: what it changes on the weapon, armor or NPC it attaches to, and how.</summary>
/// <param name="Name">The target value, as the game names it for the mod's target type, such as <c>Ammo</c> or <c>AttackDamage</c>.</param>
/// <param name="Type">The kind of value.</param>
/// <param name="Function">How it changes the value.</param>
/// <param name="Value">The number, or 1 and 0 for a switch; for a form, the number paired with it.</param>
/// <param name="Value2">The second number of a range, as <see cref="ObjectModFunction.MultAndAdd"/> uses it.</param>
/// <param name="Form">The form, for <see cref="ObjectModValueType.FormInt"/> and <see cref="ObjectModValueType.FormFloat"/>; null for none.</param>
public sealed record ObjectModProperty(string Name, ObjectModValueType Type, ObjectModFunction Function, double Value = 0, double Value2 = 0, FormKey? Form = null);

/// <summary>Adds a property to a Fallout 4 object mod.</summary>
public sealed record AddObjectModProperty(ObjectModProperty Property) : Change;

/// <summary>Takes a property off a Fallout 4 object mod: one equal to it.</summary>
public sealed record RemoveObjectModProperty(ObjectModProperty Property) : Change;

/// <summary>Points every <see cref="ObjectModValueType.FormInt"/> property of a Fallout 4 object mod that names one form at another.</summary>
/// <param name="From">The form the properties name.</param>
/// <param name="To">The form they name instead.</param>
public sealed record SwapObjectModPropertyForm(FormKey From, FormKey To) : Change
{
    /// <summary>Whether the swap points the property at <see cref="To"/>.</summary>
    public bool Swaps(ObjectModProperty property) => property.Type == ObjectModValueType.FormInt && property.Form == From;
}

/// <summary>
/// Takes off a Fallout 4 object mod every property of a name, every <see cref="ObjectModValueType.FormInt"/> property holding a form, keywords
/// among them, or every <see cref="ObjectModValueType.FormFloat"/> pair naming a form.
/// </summary>
/// <param name="Name">The name whose properties go whatever they hold; null to take them off by <paramref name="Form"/>.</param>
/// <param name="Form">The form whose properties go; null when <paramref name="Name"/> names them.</param>
/// <param name="Pair">Whether the form's pairs go rather than the properties holding it.</param>
public sealed record DropObjectModProperties(string? Name, FormKey? Form = null, bool Pair = false) : Change
{
    /// <summary>Whether the property goes.</summary>
    public bool Drops(ObjectModProperty property) =>
        Name is not null ? property.Name == Name : property.Form == Form && property.Type == (Pair ? ObjectModValueType.FormFloat : ObjectModValueType.FormInt);

    /// <summary>Whether the keyword, as an object mod's <c>Keywords</c> property adding it, goes.</summary>
    public bool DropsKeyword(KeywordRef keyword) => Name == "Keywords" || (Name is null && !Pair && keyword is KeywordForm form && form.FormKey == Form);
}
