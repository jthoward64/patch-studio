// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>What kind of part of a record a change decides.</summary>
public enum ChangePartKind
{
    /// <summary>Whether it carries a keyword.</summary>
    Keyword,

    /// <summary>Its name, tags included.</summary>
    Name,

    /// <summary>Its description.</summary>
    Description,

    /// <summary>Another text the game shows for it.</summary>
    Text,

    /// <summary>A numeric field.</summary>
    Field,

    /// <summary>A link to another form.</summary>
    Link,

    /// <summary>A flag.</summary>
    Flag,

    /// <summary>Whether a list of it holds a form.</summary>
    Entry,

    /// <summary>Whether it offers an attach parent slot.</summary>
    AttachParentSlot,

    /// <summary>Whether it carries an object mod property.</summary>
    ObjectModProperty,

    /// <summary>Whether it takes a biped slot.</summary>
    BipedSlot,

    /// <summary>Whether it has a trait.</summary>
    Trait,

    /// <summary>The name of a record's object templates of one name.</summary>
    ObjectTemplateName,

    /// <summary>What it links to in place of a form.</summary>
    LinksTo,

    /// <summary>How many of an item a recipe takes.</summary>
    Ingredient,

    /// <summary>A field a generated layer carries as it stores the record.</summary>
    CarriedField,

    /// <summary>The range one of an NPC's stats is rolled from.</summary>
    StatRange,
}
