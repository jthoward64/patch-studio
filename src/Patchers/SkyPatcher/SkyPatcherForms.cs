// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>Form references as <c>GetFormFromIdentifier</c> resolves them (utility.cpp:158-196).</summary>
internal static class SkyPatcherForms
{
    /// <summary>A <c>Plugin|hex</c> form of a loaded plugin; null otherwise, and for an editor ID.</summary>
    public static FormKey? Resolve(string reference, IModlistContext modlist)
    {
        var bar = reference.IndexOf('|', StringComparison.Ordinal);
        if (bar < 0
            || modlist.LoadOrder.FirstOrDefault(p => p.FileName.String.Equals(reference[..bar], StringComparison.OrdinalIgnoreCase)) is not { IsNull: false } plugin
            || Hex(reference[(bar + 1)..]) is not { } id)
        {
            return null;
        }
        // a light plugin's forms take only the low 12 bits, so a load-order prefix is ignored
        return new FormKey(plugin, id & (plugin.Type == ModType.Light ? 0xFFFu : 0xFFFFFFu));
    }

    /// <summary>A keyword the load order defines, by <c>Plugin|hex</c> or editor ID; null otherwise.</summary>
    public static FormKey? Keyword(string reference, IModlistContext modlist) =>
        reference.Contains('|', StringComparison.Ordinal)
            ? Resolve(reference, modlist) is { } form && modlist.KeywordEditorId(form) is not null ? form : null
            : modlist.FindKeyword(reference);

    // std::stoul(text, nullptr, 16): leading space and 0x allowed, stops at the first non-hex character
    private static uint? Hex(string text)
    {
        var i = 0;
        while (i < text.Length && CText.IsSpace(text[i]))
        {
            i++;
        }
        if (i + 2 < text.Length && text[i] == '0' && text[i + 1] is 'x' or 'X' && char.IsAsciiHexDigit(text[i + 2]))
        {
            i += 2;
        }
        var end = i;
        while (end < text.Length && char.IsAsciiHexDigit(text[end]))
        {
            end++;
        }
        return end > i && ulong.TryParse(text[i..end], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value) && value <= uint.MaxValue
            ? (uint)value
            : null;
    }
}
