// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>CCOR's global variables by editor ID, and the editor IDs of what a condition names.</summary>
internal sealed class CcorGlobals(IModlistContext modlist)
{
    private static readonly string[] Named = ["GlobalShort", "GlobalInt", "GlobalFloat", "GlobalUnknown", "Perk"];

    private readonly ConcurrentDictionary<string, FormKey?> _globals = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The global of the editor ID; null when none is loaded, as when CCOR is not.</summary>
    public FormKey? Of(string editorId) => _globals.GetOrAdd(editorId, id => modlist.FormsNamed(id) is [var form, ..] ? form : null);

    /// <summary>The editor ID of a keyword, global or perk a condition names; empty for another.</summary>
    public string EditorIdOf(FormKey form) =>
        modlist.KeywordEditorId(form) ?? Named.Select(t => modlist.Record(form, t)?.EditorId).FirstOrDefault(e => e is not null) ?? "";
}
