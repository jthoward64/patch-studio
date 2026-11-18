// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>What a KID reference names (FormData.cpp:6-17).</summary>
internal abstract record KidReference
{
    /// <summary><c>ID~Plugin</c>; null form when it names nothing loaded.</summary>
    public sealed record Form(FormKey? Key) : KidReference;

    /// <summary><c>0xID</c>, a runtime form ID, which depends on load order indexes.</summary>
    public sealed record RuntimeId(string Text) : KidReference;

    /// <summary>An editor ID, or a plugin name when it ends in a lower-case plugin extension.</summary>
    public sealed record Name(string Text) : KidReference
    {
        public bool IsPlugin => Text.EndsWith(".esm", StringComparison.Ordinal) || Text.EndsWith(".esp", StringComparison.Ordinal) || Text.EndsWith(".esl", StringComparison.Ordinal);
    }

    /// <returns>The reference; null when its form ID has no hex digit, which throws in KID and skips the line.</returns>
    public static KidReference? Parse(string text, IModlistContext modlist)
    {
        if (text.Count(c => c == '~') == 1)
        {
            var tilde = text.IndexOf('~', StringComparison.Ordinal);
            return Hex(text[..tilde]) is { } id ? new Form(Resolve(id, text[(tilde + 1)..], modlist)) : null;
        }
        return text.Length > 2 && text[0] == '0' && text[1] is 'x' or 'X' && text[2..].All(char.IsAsciiHexDigit) ? new RuntimeId(text) : new Name(text);
    }

    // compileIndex << 24 + smallFileCompileIndex << 12 + ID, the ID unmasked: one too large for its plugin names another plugin's form
    private static FormKey? Resolve(uint id, string plugin, IModlistContext modlist) =>
        modlist.LoadOrder.FirstOrDefault(p => p.FileName.String.Equals(plugin, StringComparison.OrdinalIgnoreCase)) is { IsNull: false } key
        && id <= (key.Type == ModType.Light ? 0xFFFu : 0xFFFFFFu)
            ? new FormKey(key, id)
            : null;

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
        return end > i && ulong.TryParse(text[i..end], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value) ? (uint)(value & uint.MaxValue) : null;
    }
}
