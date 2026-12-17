// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>Where the FIS picker shows each tag FallUI knows: under the tree's groups, or an addon's taggroup the tree does not name.</summary>
internal sealed class FisPlacement
{
    private static readonly IReadOnlyList<FisTreeNode> Nodes = [.. FisTree.Tabs.SelectMany(t => t.Nodes).SelectMany(n => n.All)];

    private readonly FisConfig _config;
    private readonly Dictionary<FisTreeNode, List<string>> _taken = [with(ReferenceEqualityComparer.Instance)];
    private readonly Lazy<Dictionary<string, string>> _categories;

    public FisPlacement(FisConfig config)
    {
        _config = config;
        _categories = new(Categories);
        var grouped = config.Categories.Groups.SelectMany(g => g.Tags).ToHashSet(StringComparer.Ordinal);
        foreach (var tag in config.Tags.All.Select(t => t.Keyword).Where(t => !grouped.Contains(t)))
        {
            var named = config.Tags.LateGroups.GetValueOrDefault(tag);
            var node = Nodes.FirstOrDefault(n => named is not null && n.Groups.Contains(named)) ?? Nodes.FirstOrDefault(n => n.Takes?.Invoke(tag) == true);
            if (node is not null)
            {
                (_taken.TryGetValue(node, out var tags) ? tags : _taken[node] = []).Add(tag);
            }
        }
        var unknown = config.Categories.Groups.Where(g => !FisTree.Known.Contains(g.Id)).ToList();
        Addons = [.. unknown.Where(g => !unknown.Any(o => o.Groups.Contains(g.Id)))];
    }

    /// <summary>The addons' taggroups the tree does not name and no other such taggroup holds, in the order first defined.</summary>
    public IReadOnlyList<FisTaggroup> Addons { get; }

    /// <summary>
    /// The tags a group of the tree shows: its FIS taggroups' own, then those in no taggroup that name one of its taggroups
    /// this modlist does not define, or that it takes, then those it shows wherever else they are.
    /// </summary>
    public IEnumerable<string> Tags(FisTreeNode node) =>
        node.Also is { } also ? Own(node).Union(_config.Tags.All.Select(t => t.Keyword).Where(also), StringComparer.Ordinal) : Own(node);

    private IEnumerable<string> Own(FisTreeNode node) =>
        node.Groups.SelectMany(id => _config.Categories.Group(id)?.Tags ?? []).Concat(_taken.GetValueOrDefault(node) ?? []).Distinct(StringComparer.Ordinal);

    /// <summary>The tab an addon's taggroup shows under: the first whose category a FIS tab listing it shows, else the tab of none.</summary>
    public FisTreeTab Tab(FisTaggroup addon)
    {
        var sources = _config.Categories.Sources(addon.Id);
        return FisTree.Tabs.FirstOrDefault(t => t.Category is { } category && sources.Contains(category)) ?? FisTree.Tabs.First(t => t.Category is null);
    }

    /// <summary>The name of the first group a tag is in, in tree order and then the addons' taggroups, else the first also showing it.</summary>
    public string? Category(string tag) => _categories.Value.GetValueOrDefault(tag);

    private Dictionary<string, string> Categories()
    {
        var categories = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var node in Nodes)
        {
            foreach (var tag in Own(node))
            {
                categories.TryAdd(tag, node.Name);
            }
        }
        foreach (var group in Addons.SelectMany(Within).Where(g => g.Name is not null))
        {
            foreach (var tag in group.Tags)
            {
                categories.TryAdd(tag, _config.Names.Text(group.Name!));
            }
        }
        foreach (var node in Nodes.Where(n => n.Also is not null))
        {
            foreach (var tag in Tags(node))
            {
                categories.TryAdd(tag, node.Name);
            }
        }
        return categories;
    }

    /// <summary>A taggroup and every one under it, each once.</summary>
    public IEnumerable<FisTaggroup> Within(FisTaggroup group) => Within(group, []);

    private IEnumerable<FisTaggroup> Within(FisTaggroup group, HashSet<string> seen)
    {
        if (!seen.Add(group.Id))
        {
            yield break;
        }
        yield return group;
        foreach (var sub in group.Groups.Select(_config.Categories.Group).OfType<FisTaggroup>().SelectMany(g => Within(g, seen)))
        {
            yield return sub;
        }
    }
}
