// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>What put entries on NPCs, or took them out, as text.</summary>
internal static class EntrySources
{
    /// <param name="made">Each NPC with what did it there; null for the NPC's own plugin.</param>
    /// <param name="traitName">A Trait's name from its qualified name.</param>
    /// <returns>Their names, each once, and a line for each runtime rule among them with its mod and place, null for none.</returns>
    public static (string Text, string? Tip) Of(IEnumerable<(IRecordContext Record, EditOrigin? By)> made, Func<string, string> traitName)
    {
        var named = made.Select(m => m.By is { } by ? OriginText.Of(by, traitName) : (From: m.Record.Plugin.FileName.String, Mod: "", File: "")).Distinct().ToList();
        var rules = named.Where(n => n.File.Length > 0).Select(n => string.Join(", ", new[] { n.From, n.Mod, n.File }.Where(p => p.Length > 0))).ToList();
        return (string.Join(", ", named.Select(n => n.From).Distinct()), rules.Count > 0 ? string.Join('\n', rules) : null);
    }
}
