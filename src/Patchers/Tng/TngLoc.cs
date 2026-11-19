// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers;
using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>A form as TNG names it: an ID local to the plugin that defines it and that plugin's file name, compared exactly (BaseUtil.cpp:25-69).</summary>
/// <param name="Id">The local ID.</param>
/// <param name="Plugin">The plugin's file name.</param>
internal sealed record TngLoc(uint Id, string Plugin)
{
    private static readonly SearchValues<char> IniChars = SearchValues.Create("[=:]");

    /// <summary><c>ID~Plugin</c>, the ID read as <c>strtoul</c> with base 0 reads it whole, the plugin unquoted; a bare ID is Skyrim.esm's.</summary>
    /// <returns>Null when the ID does not read.</returns>
    public static TngLoc? Parse(string text)
    {
        var tilde = text.IndexOf('~', StringComparison.Ordinal);
        return text.Length == 0 || CNumbers.Stoul(tilde < 0 ? text : text[..tilde], 0) is not { Value: { } id, Whole: true } ? null
            : new TngLoc((uint)id, tilde < 0 ? "Skyrim.esm" : Unquoted(text[(tilde + 1)..]));
    }

    /// <summary>A plugin name as TNG reads it, one pair of quotes around it dropped.</summary>
    public static string Unquoted(string name) => name.Length >= 2 && name[0] == '"' && name[^1] == '"' ? name[1..^1] : name;

    /// <summary>The record's location, as its form key spells the plugin.</summary>
    public static TngLoc Of(FormKey form) => new(form.ID, form.ModKey.FileName);

    /// <summary>As TNG writes it: lower-case hex, the plugin quoted when it holds an ini character (BaseUtil.cpp:40-48, 82-87).</summary>
    public override string ToString() =>
        $"0x{Id.ToString("x", CultureInfo.InvariantCulture)}~{(Plugin.AsSpan().ContainsAny(IniChars) ? $"\"{Plugin}\"" : Plugin)}";
}
