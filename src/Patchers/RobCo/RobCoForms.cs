// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>Form references as <c>GetFormFromIdentifier</c> resolves them (utility.cpp:178-228): <c>Plugin|hex</c> only.</summary>
internal static class RobCoForms
{
    /// <returns>The form; null when the text names no form of a loaded plugin.</returns>
    /// <remarks>Whether a form of another type is at that ID is not checked here, except keywords by <see cref="Keyword"/>.</remarks>
    public static FormKey? Resolve(string reference, IModlistContext modlist)
    {
        var bar = reference.IndexOf('|', StringComparison.Ordinal);
        if (bar < 0
            || modlist.LoadOrder.FirstOrDefault(p => p.FileName.String.Equals(reference[..bar], StringComparison.OrdinalIgnoreCase)) is not { IsNull: false } plugin
            || Hex(reference[(bar + 1)..]) is not { } id)
        {
            return null;
        }
        // a light plugin's forms take only the low 12 bits
        return new FormKey(plugin, id & (plugin.Type == ModType.Light ? 0xFFFu : 0xFFFFFFu));
    }

    /// <summary>A keyword the load order defines; null for anything else.</summary>
    public static FormKey? Keyword(string reference, IModlistContext modlist) =>
        Resolve(reference, modlist) is { } form && modlist.KeywordEditorId(form) is not null ? form : null;

    // std::stoul(text, &end, 16) taking the whole text: leading space, a sign and 0x allowed, nothing after
    private static uint? Hex(string text)
    {
        var i = 0;
        while (i < text.Length && CText.IsSpace(text[i]))
        {
            i++;
        }
        var negative = i < text.Length && text[i] == '-';
        if (i < text.Length && text[i] is '+' or '-')
        {
            i++;
        }
        if (i + 1 < text.Length && text[i] == '0' && text[i + 1] is 'x' or 'X' && i + 2 < text.Length && char.IsAsciiHexDigit(text[i + 2]))
        {
            i += 2;
        }
        var digits = text[i..];
        if (digits.Length == 0 || !digits.All(char.IsAsciiHexDigit)
            || !ulong.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value) || value > uint.MaxValue)
        {
            return null;
        }
        return negative ? unchecked((uint)-(long)value) : (uint)value;
    }
}
