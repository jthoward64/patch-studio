// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's taggroups and container tabs, merged across category files in load order as FallUI's Categorization merges them.</summary>
internal sealed class FisCategories(FisMcm mcm)
{
    private readonly Dictionary<string, FisTaggroup> _groups = [with(StringComparer.Ordinal)];
    private readonly List<string> _groupOrder = [];
    private readonly Dictionary<string, FisTab> _tabs = [with(StringComparer.Ordinal)];
    private readonly List<string> _tabOrder = [];

    /// <summary>The taggroups, in the order first defined.</summary>
    public IEnumerable<FisTaggroup> Groups => _groupOrder.Select(id => _groups[id]);

    /// <summary>The container tabs, in the order the container menu shows them.</summary>
    public IEnumerable<FisTab> Tabs => _tabOrder.Select(id => _tabs[id]);

    public FisTaggroup? Group(string id) => _groups.GetValueOrDefault(id);

    /// <summary>Merges a <c>&lt;TagCategories&gt;</c> file.</summary>
    public void Read(XElement categories)
    {
        foreach (var node in categories.Elements("taggroups").Elements("taggroup").Where(n => mcm.When((string?)n.Attribute("when"))))
        {
            var id = (string?)node.Attribute("id") ?? "";
            if (!_groups.TryGetValue(id, out var group))
            {
                _groups[id] = group = new FisTaggroup(id);
                _groupOrder.Add(id);
            }
            group.Update(node);
        }
        foreach (var node in categories.Elements("container").Elements("tab").Where(n => mcm.When((string?)n.Attribute("when"))))
        {
            var id = (string?)node.Attribute("id") ?? "";
            if (!_tabs.TryGetValue(id, out var tab))
            {
                _tabs[id] = tab = new FisTab(id);
                _tabOrder.Add(id);
            }
            tab.Update(node);
            if ((string?)node.Attribute("sortAfter") is { Length: > 0 } after && _tabOrder.Contains(after))
            {
                _tabOrder.Remove(id);
                _tabOrder.Insert(_tabOrder.IndexOf(after) + 1, id);
            }
        }
    }

    /// <summary>Adds tags placed by their own <c>addto-taggroup</c> or <c>category</c>, once every file is read.</summary>
    public void Place(IReadOnlyDictionary<string, string> lateGroups)
    {
        foreach (var (tag, id) in lateGroups)
        {
            if (_groups.TryGetValue(id, out var group) && !group.Tags.Contains(tag))
            {
                group.Tags.Add(tag);
            }
        }
    }

    /// <summary>Every tag a taggroup holds, directly or through the taggroups it includes, in order.</summary>
    public IEnumerable<string> TagsOf(FisTaggroup group) => TagsOf(group, []);

    private IEnumerable<string> TagsOf(FisTaggroup group, HashSet<string> seen)
    {
        if (!seen.Add(group.Id))
        {
            yield break;
        }
        foreach (var tag in group.Tags)
        {
            yield return tag;
        }
        foreach (var sub in group.Groups.Select(Group).OfType<FisTaggroup>())
        {
            foreach (var tag in TagsOf(sub, seen))
            {
                yield return tag;
            }
        }
    }
}
