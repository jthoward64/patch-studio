// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>
/// A folder scanning its records (skypatcher.md section 7): named records patched outright; unless only names are given, every live record scanned, gated by
/// <c>filterByModNames</c>, matching any positive group or every record when no positive key is given, then exclusions and restrictions.
/// </summary>
internal abstract class ScanFolder : SkyPatcherFolder
{
    /// <summary>The key excluding records by form; null for none.</summary>
    protected virtual string? ExcludedKey => Filter + "Excluded";

    /// <summary>Whether it reads <c>filterByKeywords</c>, <c>Or</c> and <c>Excluded</c> as the record's keywords.</summary>
    protected virtual bool Keywords => true;

    /// <summary>Whether it reads <c>filterByEditorIdContains</c>, <c>Or</c> and <c>Excluded</c>.</summary>
    protected virtual bool EditorIds => true;

    /// <summary>Whether it reads <c>filterByNameContains</c>, <c>Or</c> and <c>Excluded</c>.</summary>
    protected virtual bool Names => false;

    /// <summary>Whether the game keeps its records' editor IDs without po3 Tweaks, as for races and cells.</summary>
    protected virtual bool KeepsEditorIds => false;

    /// <summary>What a line without positive filters matches.</summary>
    protected virtual RuleFilter CatchAll => RuleFilters.Everything;

    /// <summary>Whether it reads <c>hasPlugins</c> and <c>hasPluginsOr</c>.</summary>
    protected virtual bool HasPlugins => false;

    /// <summary>The folder's own positive groups: whether its key is given, and the group; a null group holds for nothing.</summary>
    protected virtual IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) => [];

    /// <summary>The folder's own exclusions.</summary>
    protected virtual IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [];

    /// <summary>Conditions every scanned record must also meet.</summary>
    protected virtual IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) => [];

    /// <summary>The line's actions in the order <c>patch()</c> applies them.</summary>
    protected abstract IEnumerable<Change> Actions(SkyPatcherLineReader line);

    /// <summary>The line's actions as steps applied in order, each held to its own condition on the record as the steps before leave it.</summary>
    /// <param name="line">The line.</param>
    /// <param name="filter">Which records the line patches.</param>
    protected virtual IEnumerable<(RuleFilter? Condition, IEnumerable<Change> Changes)> Steps(SkyPatcherLineReader line, RuleFilter filter) => [(null, Actions(line))];

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line)
    {
        if (HasPlugins && line.Gated())
        {
            return [];
        }
        List<(bool Given, RuleFilter? Group)> groups = [];
        if (Keywords)
        {
            groups.Add(Given(line.Group("filterByKeywords", "filterByKeywordsOr", line.HasKeyword)));
        }
        if (EditorIds)
        {
            groups.Add(Given(line.Group("filterByEditorIdContains", "filterByEditorIdContainsOr", EditorIdContains(line))));
        }
        if (Names)
        {
            groups.Add(Given(line.Group("filterByNameContains", "filterByNameContainsOr", SkyPatcherLineReader.NameContains)));
        }
        groups.AddRange(OwnGroups(line));
        var named = line.Listed(Filter);
        var given = groups.Any(g => g.Given);
        RuleFilter? scan = null;
        if (!named || given)
        {
            List<RuleFilter?> excluded = [.. OwnExclusions(line)];
            if (Keywords)
            {
                excluded.Add(line.AnyOf("filterByKeywordsExcluded", line.HasKeyword));
            }
            if (EditorIds)
            {
                excluded.Add(line.AnyOf("filterByEditorIdContainsExcluded", EditorIdContains(line)));
            }
            if (Names)
            {
                excluded.Add(line.AnyOf("filterByNameContainsExcluded", SkyPatcherLineReader.NameContains));
            }
            if (ExcludedKey is { } key)
            {
                excluded.Add(line.Named(key));
            }
            scan = RuleFilters.All(
            [
                line.ModNames(),
                new Negated(new IsDeleted()),
                new AnyOf([.. groups.Where(g => g.Given).Select(g => g.Group ?? RuleFilters.Nothing), .. given ? [] : new[] { CatchAll }]),
                new Negated(new AnyOf([.. excluded.OfType<RuleFilter>()])),
                .. Restrictions(line),
            ]);
        }
        var filter = RuleFilters.All(RuleFilters.Types(RecordTypes), new AnyOf([line.Named(Filter), .. scan is null ? [] : new[] { scan }]));
        return Steps(line, filter).SelectMany(s => One(s.Condition is null ? filter : RuleFilters.All(filter, s.Condition), s.Changes));
    }

    protected static (bool Given, RuleFilter? Group) Given(RuleFilter? group) => (group is not null, group);

    protected Func<string, RuleFilter?> EditorIdContains(SkyPatcherLineReader line) => KeepsEditorIds ? SkyPatcherLineReader.KeptEditorIdContains : line.EditorIdContains;
}
