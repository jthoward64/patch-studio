// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>A text the game shows for a record beyond its name and description.</summary>
public enum RecordText
{
    /// <summary>An activator's or flora's activation prompt, such as <c>Harvest</c>.</summary>
    ActivateText,

    /// <summary>An NPC's short name.</summary>
    ShortName,

    /// <summary>A word of power's translation.</summary>
    WordTranslation,

    /// <summary>A region's name on the map.</summary>
    MapName,

    /// <summary>A book's text when read.</summary>
    BookText,

    /// <summary>A message box button's text, by its position among the buttons from 0.</summary>
    ButtonText,

    /// <summary>A perk's activation choice label, by its script fragment index.</summary>
    ChoiceLabel,

    /// <summary>A perk's text entry point, by its position among them from 0.</summary>
    PerkText,

    /// <summary>A quest objective's text, by the objective's index.</summary>
    ObjectiveText,

    /// <summary>A dialogue response's line, by its response number.</summary>
    ResponseText,

    /// <summary>A dialogue response's prompt, the line the player picks.</summary>
    Prompt,

    /// <summary>A placed map marker's name.</summary>
    MarkerName,

    /// <summary>A text game setting's value.</summary>
    SettingText,
}

/// <summary>Replaces a text the game shows for the record beyond its name and description.</summary>
/// <param name="Text">Which text.</param>
/// <param name="Value">The new text.</param>
/// <param name="Index">Which of several, for the texts that say how they count; null for the others.</param>
public sealed record SetText(RecordText Text, string Value, int? Index = null) : Change;
