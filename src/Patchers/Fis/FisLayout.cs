// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags laid out as a tab and a tag, the tags in sections as <see cref="FisTree"/> groups them.</summary>
internal sealed class FisLayout
{
    private readonly FisConfig _config;
    private readonly FisPlacement _placement;
    private readonly HashSet<string> _reached = [with(StringComparer.Ordinal)];

    private FisLayout(FisConfig config, FisPlacement placement) => (_config, _placement) = (config, placement);

    /// <summary>A choice of tab, with a Guess button picking the tab from the record's type, then of tag; and for naming rules, tagging by configuration.</summary>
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
        var all = new List<TraitOptions>();
        foreach (var tab in FisTree.Tabs)
        {
            var badges = new List<TraitOptions>();
            var sections = Sections(tab, badges);
            if (sections.Count == 0)
            {
                continue;
            }
            if (tab.Category is { } category)
            {
                byCategory[category] = tab.Name;
            }
            all.AddRange(sections.Select(s => s with { Name = Punctuation.Qualified(s.Name!, tab.Name) }));
            branches.Add(new TraitBranch(tab.Name, Content(sections, badges), Icon(tab.Category is { } c ? _config.Categories.IconTag(c) : null)));
        }
        // last, so a record's tag shows under its own tab first
        if (branches.Count > 1)
        {
            branches.Add(new TraitBranch(Strings.NodeAll, new TraitSelect(Strings.NodeTag, all)));
        }
        var guess = new TraitSidecar(
            Strings.GuessLabel,
            Strings.GuessDescription,
            r => FisGuess.Category(r) is { } category ? byCategory.GetValueOrDefault(category) : null);
        return new TraitChoice(Strings.NodeTab, branches, guess);
    }

    // the second slot is offered where a taggroup is split into lists, for the tags of those
    private static TraitNode Content(List<TraitOptions> sections, List<TraitOptions> badges)
    {
        var tag = new TraitSelect(Strings.NodeTag, sections);
        return badges.Count == 0
            ? tag
            : new TraitPair(
                tag,
                new TraitSelect(Strings.NodeSecondTag, [.. badges.Select(b => b with { Traits = [.. b.Traits.Select(t => FisSlotTrait.NameOf(t, true))] })]),
                [.. badges.SelectMany(b => b.Traits).Distinct().Select(t => new SlotOption(FisSlotTrait.NameOf(t, false), FisSlotTrait.NameOf(t, true)))]);
    }

    // sections of one name are one
    private List<TraitOptions> Sections(FisTreeTab tab, List<TraitOptions> badges)
    {
        var addons = _placement.Addons.Where(a => ReferenceEquals(_placement.Tab(a), tab)).ToList();
        var sections = tab.Nodes.SelectMany(n => Node(n, null, addons, badges)).ToList();
        if (!tab.Nodes.SelectMany(n => n.All).Any(n => n.Addons))
        {
            sections.AddRange(Groups(addons, null));
        }
        if (tab.Category is null)
        {
            sections.Add(new TraitOptions(Strings.NodeUnlisted, [.. _config.Tags.All.Select(t => t.Keyword).Where(t => !_reached.Contains(t))]));
        }
        return [.. sections.Where(s => s.Traits.Count > 0).GroupBy(s => s.Name).Select(g => new TraitOptions(g.Key, [.. g.SelectMany(s => s.Traits).Distinct()]))];
    }

    // a group's own tags with the generic ones first, the lists it is split into, then its subgroups
    private List<TraitOptions> Node(FisTreeNode node, string? under, IReadOnlyList<FisTaggroup> addons, List<TraitOptions> badges)
    {
        var name = Under(under, node.Name);
        var split = node.Groups.Select(FisOverlay.Pairs.GetValueOrDefault).FirstOrDefault(p => p is not null);
        var generic = node.Groups.Select(FisOverlay.Generic.GetValueOrDefault).FirstOrDefault(g => g is not null) ?? [];
        var tags = Defined(_placement.Tags(node).Where(t => split?.Tags.Contains(t) != true));
        List<TraitOptions> sections = [new(name, [.. generic.Where(tags.Contains), .. tags.Except(generic)])];
        if (split is not null)
        {
            List<TraitOptions> lists = [new(Under(name, split.FirstName), Defined(split.First)), new(Under(name, split.SecondName), Defined(split.Second))];
            sections.AddRange(lists);
            badges.AddRange(lists.Where(l => l.Traits.Count > 0));
        }
        sections.AddRange(node.Children.SelectMany(c => Node(c, name, addons, badges)));
        if (node.Addons)
        {
            sections.AddRange(Groups(addons, name));
        }
        return sections;
    }

    // addons' taggroups, each with the taggroups it holds
    private IEnumerable<TraitOptions> Groups(IEnumerable<FisTaggroup> addons, string? under) =>
        addons.SelectMany(_placement.Within).Select(g => new TraitOptions(Under(under, _config.Names.Text(g.Name ?? g.Id)), Defined(g.Tags)));

    private PreviewIcon? Icon(string? tag) => tag is null ? null : FisIcons.For(tag, _config);

    // tags FallUI knows, recorded as reached as they are laid out
    private List<string> Defined(IEnumerable<string> tags)
    {
        List<string> defined = [.. tags.Where(t => _config.Tags.Get(t) is not null).Distinct(StringComparer.Ordinal)];
        _reached.UnionWith(defined);
        return defined;
    }

    private static string Under(string? group, string name) => group is null ? name : Strings.FormatNodeUnder(group, name);
}
