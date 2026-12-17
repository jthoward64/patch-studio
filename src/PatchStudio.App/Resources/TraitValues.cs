// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.Resources;

/// <summary>The values Traits are set to, as the user reads and types them.</summary>
internal static class TraitValues
{
    /// <returns>The value as the user's culture writes it; null for none.</returns>
    /// <param name="value">The value.</param>
    public static string? Text(TraitValue? value) => value switch
    {
        null => null,
        NumberValue number => RecordLabels.Number(number.Value),
        TextValue text => text.Value,
    };

    /// <returns>A Trait's name with the value it is set to; the name alone for none.</returns>
    /// <param name="name">The Trait's name.</param>
    /// <param name="value">The value.</param>
    public static string Named(string name, TraitValue? value) => Text(value) is { } text ? Punctuation.Labeled(name, text) : name;

    /// <returns>The value typed for a Trait.</returns>
    /// <param name="text">What was typed.</param>
    /// <param name="trait">The Trait.</param>
    /// <exception cref="FormatException">It is not a number where one is needed, or not a value the Trait takes; the message names the Trait.</exception>
    public static TraitValue Read(string text, SessionTrait trait)
    {
        var value = trait.Trait is IValueTrait { Kind: TraitValueKind.Text } ? TraitValue.Of(text)
            : NumberText.Read(text) is { } number ? TraitValue.Of(number)
            : throw new FormatException(Formats.Format(Formats.EditInvalidNumber, trait.Trait.Info.DisplayName));
        return trait.Takes(value) ? value : throw new FormatException(Formats.Format(Formats.TraitValueRefused, trait.Trait.Info.DisplayName));
    }
}
