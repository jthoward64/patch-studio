// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Contract.Layout;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags laid out as its container tabs and taggroups group them, with <see cref="FisOverlay"/> applied.</summary>
internal sealed class FisLayout
{
    private static readonly HashSet<string> PairTags = [.. FisOverlay.Pairs.Values.SelectMany(p => p.Tags)];

    private readonly FisConfig _config;
    private readonly HashSet<string> _reached = [with(StringComparer.Ordinal)];

    private FisLayout(FisConfig config) => _config = config;

    /// <summary>A choice of container tab, with a Guess button picking the tab from the record's type.</summary>
    public static TraitNode Build(FisConfig config) => new FisLayout(config).Root();

    private TraitChoice Root()
    {
        var branches = new List<TraitBranch>();
        var byTab = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tab in _config.Categories.Tabs)
        {
            var groups = tab.Groups.Select(id => Group(id, [])).OfType<TraitNode>().ToList();
            if (groups.Count > 0)
            {
                var name = Unique(_config.Names.Text(tab.Name ?? tab.Id), branches);
                byTab[tab.Id] = name;
                branches.Add(new TraitBranch(name, new TraitSection(null, groups), tab.IconTag is { } icon ? FisIcons.For(icon, _config) : null));
            }
        }
        if (Other() is { } other)
        {
            branches.Add(new TraitBranch("Other", other));
        }
        var guess = new TraitSidecar(
            "Guess",
            "Picks the container tab FallUI shows the item under",
            r => FisGuess.Tab(r, _config.Categories.Tabs) is { } tab ? byTab.GetValueOrDefault(tab.Id) : null);
        return new TraitChoice("Tag", branches, guess);
    }

    [SuppressMessage("Performance", "CA1859", Justification = "Returns a section or, for a taggroup without subgroups, a select")]
    private TraitNode? Group(string id, HashSet<string> seen)
    {
        if (!seen.Add(id) || _config.Categories.Group(id) is not { } group)
        {
            return null;
        }
        var name = _config.Names.Text(group.Name ?? id);
        var own = Own(group);
        var subs = group.Groups.Select(g => Group(g, seen)).OfType<TraitNode>().ToList();
        if (subs.Count > 0)
        {
            if (own is not null)
            {
                subs.Insert(0, own with { Name = null });
            }
            return new TraitSection(name, subs);
        }
        if (own is null)
        {
            return null;
        }
        return own with { Name = name };
    }

    // a taggroup's own tags: a pair under its generic tags, generic tags over the rest, or one select
    private TraitSelect? Own(FisTaggroup group)
    {
        var pair = FisOverlay.Pairs.GetValueOrDefault(group.Id);
        var tags = Defined(group.Tags.Where(t => pair is not null ? !pair.Tags.Contains(t) : !PairTags.Contains(t))).ToList();
        if (pair is not null)
        {
            var refinement = new TraitPair(null, pair.FirstName, Options(pair.First), pair.SecondName, Options(pair.Second));
            return new TraitSelect(null, [.. Generic(group.Id, tags).Concat(tags).Distinct()], Refinement: refinement);
        }
        var generic = Generic(group.Id, tags).ToList();
        var rest = tags.Except(generic).ToList();
        if (generic.Count > 0 && rest.Count > 0)
        {
            return new TraitSelect(null, generic, Refinement: new TraitSelect(null, rest));
        }
        return tags.Count > 0 ? new TraitSelect(null, tags) : null;
    }

    private IEnumerable<string> Generic(string group, IEnumerable<string> tags) =>
        FisOverlay.Generic.TryGetValue(group, out var generic) ? Defined(generic.Where(tags.Contains)) : [];

    private List<SlotOption> Options(IEnumerable<string> tags) =>
        [.. Defined(tags).Select(t => new SlotOption(FisSlotTrait.NameOf(t, false), FisSlotTrait.NameOf(t, true)))];

    private TraitSection? Other()
    {
        var lists = FisOverlay.Ungrouped
            .Select(u => (u.Name, Tags: Unreached(u.Tags).ToList()))
            .Where(u => u.Tags.Count > 0)
            .Select(u => (TraitNode)new TraitSelect(u.Name, u.Tags))
            .ToList();
        var listed = FisOverlay.Ungrouped.SelectMany(u => u.Tags).ToHashSet(StringComparer.Ordinal);
        var unlisted = Unreached(_config.Tags.All.Select(t => t.Keyword).Where(t => !listed.Contains(t))).ToList();
        if (unlisted.Count > 0)
        {
            lists.Add(new TraitSelect("Unlisted", unlisted));
        }
        return lists.Count > 0 ? new TraitSection(null, lists) : null;
    }

    private IEnumerable<string> Unreached(IEnumerable<string> tags) => tags.Where(t => _config.Tags.Get(t) is not null && !_reached.Contains(t));

    // tags FallUI knows, recorded as reached by the tabs as they are laid out
    private IEnumerable<string> Defined(IEnumerable<string> tags)
    {
        foreach (var tag in tags.Where(t => _config.Tags.Get(t) is not null))
        {
            _reached.Add(tag);
            yield return tag;
        }
    }

    private static string Unique(string name, List<TraitBranch> branches)
    {
        var unique = name;
        for (var i = 2; branches.Any(b => b.Name == unique); i++)
        {
            unique = $"{name} ({i})";
        }
        return unique;
    }
}
