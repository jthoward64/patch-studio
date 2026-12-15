// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags laid out as <see cref="FisTree"/> groups them, with <see cref="FisOverlay"/>'s pairs and generic tags.</summary>
internal sealed partial class FisLayout
{
    private static readonly HashSet<string> PairTags = [.. FisOverlay.Pairs.Values.SelectMany(p => p.Tags)];

    private readonly FisConfig _config;
    private readonly FisPlacement _placement;
    private readonly HashSet<string> _reached = [with(StringComparer.Ordinal)];

    private FisLayout(FisConfig config, FisPlacement placement) => (_config, _placement) = (config, placement);

    /// <summary>A choice of tab, with a Guess button picking the tab from the record's type, then of group; and for naming rules, tagging by configuration.</summary>
    /// <param name="config">FIS as installed.</param>
    /// <param name="placement">Where each tag shows.</param>
    /// <param name="packs">Whether mods ship Complex Sorter rules, which naming rules can be tagged by.</param>
    /// <param name="actions">The Traits of Complex Sorter's actions, each a checkbox under the plugin its category names.</param>
    public static TraitNode Build(FisConfig config, FisPlacement placement, bool packs, IReadOnlyList<ITrait> actions) =>
        packs
            ? new TraitSection(null,
            [
                new FisLayout(config, placement).Root(),
                new TraitCheckboxes(Strings.NodeNamingRule, [FisConfigurationTrait.TraitName]),
                .. actions.GroupBy(a => a.Info.Category).Select(g => new TraitCheckboxes(g.Key, [.. g.Select(a => a.Info.Name)])),
            ])
            : new FisLayout(config, placement).Root();

    // the tab of no category comes last, so what it leaves unreached is unlisted
    private TraitChoice Root()
    {
        var branches = new List<TraitBranch>();
        var byCategory = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tab in FisTree.Tabs)
        {
            var addons = _placement.Addons.Where(a => ReferenceEquals(_placement.Tab(a), tab)).ToList();
            var groups = tab.Nodes.Select(n => Node(n, addons)).OfType<TraitBranch>().ToList();
            if (!tab.Nodes.SelectMany(n => n.All).Any(n => n.Addons))
            {
                groups.AddRange(addons.Select(a => Group(a.Id, [])).OfType<TraitBranch>());
            }
            if (tab.Category is null && Unlisted() is { } unlisted)
            {
                groups.Add(unlisted);
            }
            if (Choice(Strings.NodeGroup, groups, true) is ({ } content, var preset))
            {
                if (tab.Category is { } category)
                {
                    byCategory[category] = tab.Name;
                }
                branches.Add(new TraitBranch(tab.Name, content, Icon(tab.Category is { } c ? _config.Categories.IconTag(c) : null), preset));
            }
        }
        var guess = new TraitSidecar(
            Strings.GuessLabel,
            Strings.GuessDescription,
            r => FisGuess.Category(r) is { } category ? byCategory.GetValueOrDefault(category) : null);
        return new TraitChoice(Strings.NodeTab, branches, guess);
    }

    private TraitBranch? Node(FisTreeNode node, IReadOnlyList<FisTaggroup> addons)
    {
        var subgroups = node.Children.Select(c => Node(c, addons)).OfType<TraitBranch>().ToList();
        if (node.Addons)
        {
            subgroups.AddRange(addons.Select(a => Group(a.Id, [])).OfType<TraitBranch>());
        }
        var icon = node.Groups.Select(id => _config.Categories.Group(id)?.IconTag).FirstOrDefault(t => t is not null);
        return Branch(node.Name, Icon(icon), _placement.Tags(node), node.Groups, subgroups);
    }

    // an addon's taggroup, with the taggroups it holds as its subgroups
    private TraitBranch? Group(string id, HashSet<string> seen)
    {
        if (!seen.Add(id) || _config.Categories.Group(id) is not { } group)
        {
            return null;
        }
        var subgroups = group.Groups.Select(g => Group(g, seen)).OfType<TraitBranch>().ToList();
        return Branch(_config.Names.Text(group.Name ?? id), Icon(group.IconTag), group.Tags, [group.Id], subgroups);
    }

    // a group's generic tag as the default, its other tags, a pair, and its subgroups under it
    private TraitBranch? Branch(string name, PreviewIcon? icon, IEnumerable<string> listed, IReadOnlyList<string> groups, List<TraitBranch> children)
    {
        var pair = groups.Select(FisOverlay.Pairs.GetValueOrDefault).FirstOrDefault(p => p is not null);
        var tags = Defined(listed.Where(t => pair is not null ? !pair.Tags.Contains(t) : !PairTags.Contains(t))).ToList();
        var generic = groups.Select(FisOverlay.Generic.GetValueOrDefault).FirstOrDefault(g => g is not null)?.Where(tags.Contains).ToList() ?? [];
        var rest = tags.Except(generic).ToList();

        // generic tags after the first are subgroups of their own; so are a pair group's tags outside the pair
        var subgroups = generic.Skip(1).Select(t => new TraitBranch(Spaced(t), new TraitSection(null, []), FisIcons.For(t, _config), t)).ToList();
        TraitNode? own;
        if (pair is not null)
        {
            own = new TraitPair(null, pair.FirstName, Options(pair.First), pair.SecondName, Options(pair.Second));
            if (rest.Count > 0)
            {
                subgroups.Add(Tags(Strings.NodeOther, rest));
            }
            if (subgroups.Count > 0)
            {
                subgroups.Insert(0, new TraitBranch(Strings.FormatNodePair(pair.FirstName, pair.SecondName), own));
                own = null;
            }
        }
        else
        {
            own = rest.Count > 0 ? new TraitSelect(Strings.NodeTag, rest) : null;
            if (own is not null && subgroups.Count > 0)
            {
                subgroups.Insert(0, Tags(Strings.NodeSpecific, rest));
                own = null;
            }
        }
        subgroups.AddRange(children);
        var preset = generic.FirstOrDefault() ?? (own is TraitSelect && rest is [var only] && subgroups.Count == 0 ? only : null);
        var (choice, lifted) = Choice(Strings.NodeSubgroup, subgroups, own is null && preset is null);
        preset ??= lifted;
        var content = Content([.. own is null ? [] : new[] { own }, .. choice is null ? Array.Empty<TraitNode>() : [choice]]);
        if (content is null && preset is null)
        {
            return null;
        }
        return new TraitBranch(name, content ?? new TraitSection(null, []), icon, preset);
    }

    // a choice of one branch is just that branch's content; a lone tag's default is handed to the enclosing branch when it may take one
    private static (TraitNode? Content, string? Default) Choice(string name, List<TraitBranch> branches, bool lift)
    {
        if (branches.Count == 0)
        {
            return (null, null);
        }
        if (branches is [var only] && (only.Default is null || (lift && TraitLayouts.Traits(only.Content).All(t => t == only.Default))))
        {
            return (only.Content, only.Default);
        }
        var unique = new List<TraitBranch>();
        foreach (var branch in branches)
        {
            unique.Add(branch with { Name = Unique(branch.Name, unique) });
        }
        return (new TraitChoice(name, unique), null);
    }

    // a lone tag is the branch's default, applied by choosing it
    private static TraitBranch Tags(string name, List<string> tags) => new(name, new TraitSelect(Strings.NodeTag, tags), Default: tags is [var only] ? only : null);

    private static TraitNode? Content(List<TraitNode> parts) => parts switch
    {
        [] => null,
        [var one] => one,
        _ => new TraitSection(null, parts),
    };

    private List<SlotOption> Options(IEnumerable<string> tags) =>
        [.. Defined(tags).Select(t => new SlotOption(FisSlotTrait.NameOf(t, false), FisSlotTrait.NameOf(t, true)))];

    // every tag FallUI knows that no group reached
    private TraitBranch? Unlisted()
    {
        var unlisted = _config.Tags.All.Select(t => t.Keyword).Where(t => !_reached.Contains(t)).ToList();
        return unlisted.Count > 0 ? Tags(Strings.NodeUnlisted, unlisted) : null;
    }

    private PreviewIcon? Icon(string? tag) => tag is null ? null : FisIcons.For(tag, _config);

    // tags FallUI knows, recorded as reached as they are laid out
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
            unique = Punctuation.Qualified(name, i.ToString(CultureInfo.CurrentCulture));
        }
        return unique;
    }

    // "FullArmor" as "Full Armor"
    private static string Spaced(string tag) => Words().Replace(tag, " $1");

    [GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial Regex Words();
}
