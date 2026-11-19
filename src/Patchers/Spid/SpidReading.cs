// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Spid;

/// <summary>An entry's filters as rule filters deciding what <see cref="SpidNpc"/> decides, for checking which NPCs a written line finds.</summary>
internal static class SpidReading
{
    /// <param name="entry">The entry.</param>
    /// <param name="modlist">Finds keywords by editor ID.</param>
    /// <param name="editorIds">Whether NPCs' editor IDs exist in game, which takes po3 Tweaks.</param>
    /// <returns>Null for filters it does not cover: partial strings, forms other than plugins, skills, traits and chance.</returns>
    public static RuleFilter? Of(SpidEntry entry, IModlistContext modlist, bool editorIds)
    {
        var (strings, forms, levels) = (entry.Strings, entry.Forms, entry.Levels);
        if (strings.Any.Count > 0 || forms.All.Count > 0 || forms.Not.Count > 0 || !forms.Match.All(f => f is SpidReference.PluginFile)
            || levels.Skills || entry.Traits != SpidTraits.None || entry.Chance < 1)
        {
            return null;
        }
        RuleFilter Exact(string text) => SpidReading.Exact(text, modlist, editorIds);
        List<RuleFilter> parts = [new RecordTypeIs("Npc"), .. strings.All.Select(Exact)];
        if (strings.Not.Count > 0)
        {
            parts.Add(new Negated(new AnyOf([.. strings.Not.Select(Exact)])));
        }
        if (strings.Match.Count > 0)
        {
            parts.Add(new AnyOf([.. strings.Match.Select(Exact)]));
        }
        if (forms.Match.Count > 0)
        {
            parts.Add(new AnyOf([.. forms.Match.Cast<SpidReference.PluginFile>().Select(p => Plugin(p.Name))]));
        }
        if (levels != SpidLevels.None)
        {
            parts.Add(new InRange(RecordField.Level, levels.Min == SpidLevels.None.Min ? null : levels.Min, levels.Max == SpidLevels.None.Max ? null : levels.Max));
        }
        return new AllOf(parts);
    }

    // a keyword the NPC or its race carries, or the NPC's name, or with po3 Tweaks its own or its template's editor ID
    private static AnyOf Exact(string text, IModlistContext modlist, bool editorIds)
    {
        var keyword = new HasKeyword(modlist.FindKeyword(text) is { } found ? new KeywordForm(found) : new RuntimeKeyword(text));
        var editorId = new TextMatches(TextSource.EditorId, TextMatch.Equals, text, TextCase.AsciiInsensitive);
        return new AnyOf(
        [
            keyword,
            new LinkedRecord(RecordLink.Race, "Race", keyword),
            new TextMatches(TextSource.Name, TextMatch.Equals, text, TextCase.AsciiInsensitive),
            .. editorIds ? Template(editorId).Prepend(editorId) : [],
        ]);
    }

    // a plugin defining the NPC or its template
    private static AnyOf Plugin(string name)
    {
        var defined = new DefinedIn(name, TextCase.AsciiInsensitive);
        return new AnyOf([defined, .. Template(defined)]);
    }

    private static IEnumerable<RuleFilter> Template(RuleFilter filter) =>
        [new LinkedRecord(RecordLink.Template, "Npc", filter), new LinkedRecord(RecordLink.Template, "LeveledNpc", filter)];
}
