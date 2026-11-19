// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>Form references as BOS's <c>GetFormWithID</c> resolves them (Util.cpp:15-43).</summary>
internal static class BosReference
{
    /// <summary><c>HEX~Plugin</c> with one <c>~</c>, the ID local to the plugin; <c>0x</c> and hex digits, a runtime form ID, found only within the
    /// game's own masters; else an editor ID.</summary>
    /// <returns>Null when it names nothing found.</returns>
    public static FormKey? Resolve(string text, IModlistContext modlist)
    {
        if (text.Count(c => c == '~') == 1)
        {
            var tilde = text.IndexOf('~', StringComparison.Ordinal);
            return CNumbers.Stoul(text[..tilde], 16).Value is { } id ? FormRefs.Local(text[(tilde + 1)..], (uint)id, modlist) : null;
        }
        if (FormRefs.IsRuntimeIdText(text))
        {
            return CNumbers.Stoul(text, 16).Value is { } runtime ? FormRefs.Runtime((uint)runtime, modlist) : null;
        }
        return text.Length > 0 ? GameEditorIds.For(modlist).Find(text) : null;
    }

    /// <summary>A key or swap field: one form, else, where a list is taken, a comma list of forms
    /// without repeats (SwapData.cpp:75-92, Util.cpp:52-89).</summary>
    public static IReadOnlyList<FormKey> List(string text, IModlistContext modlist, bool list) =>
        Resolve(text, modlist) is { } single ? [single]
        : list ? [.. text.Split(',').Select(t => Resolve(t, modlist)).OfType<FormKey>().Distinct()]
        : [];
}
