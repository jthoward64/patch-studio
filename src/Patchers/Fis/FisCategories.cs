// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// FIS's taggroups merged across category files in load order, leaving out every definition with a <c>when</c>
/// condition, and the game categories each is shown for by the container and Pip-Boy tabs listing it under any condition.
/// </summary>
internal sealed class FisCategories
{
    private readonly Dictionary<string, FisTaggroup> _groups = [with(StringComparer.Ordinal)];
    private readonly List<string> _groupOrder = [];
    private readonly Dictionary<string, FisTab> _tabs = [with(StringComparer.Ordinal)];
    private readonly List<(string Tab, string Group)> _listed = [];

    /// <summary>The taggroups, in the order first defined.</summary>
    public IEnumerable<FisTaggroup> Groups => _groupOrder.Select(id => _groups[id]);

    public FisTaggroup? Group(string id) => _groups.GetValueOrDefault(id);

    /// <summary>The <c>src</c> categories of the tabs listing a taggroup or one holding it, such as <c>WEAPONS</c>.</summary>
    public IReadOnlySet<string> Sources(string id) => Sources(id, []);

    /// <summary>The icon tag of the first tab shown for a category that has one.</summary>
    public string? IconTag(string category) =>
        _tabs.Values.FirstOrDefault(t => t.IconTag is not null && t.Sources.Contains(category))?.IconTag;

    /// <summary>Merges a <c>&lt;TagCategories&gt;</c> file.</summary>
    public void Read(XElement categories)
    {
        foreach (var node in categories.Elements("taggroups").Elements("taggroup").Where(n => n.Attribute("when") is null))
        {
            var id = (string?)node.Attribute("id") ?? "";
            if (!_groups.TryGetValue(id, out var group))
            {
                _groups[id] = group = new FisTaggroup(id);
                _groupOrder.Add(id);
            }
            group.Update(node);
        }
        foreach (var node in categories.Elements("container").Concat(categories.Elements("pipboy")).Elements("tab"))
        {
            var id = (string?)node.Attribute("id") ?? "";
            if (!_tabs.TryGetValue(id, out var tab))
            {
                _tabs[id] = tab = new FisTab(id);
            }
            if (node.Attribute("when") is null)
            {
                tab.Update(node);
            }
            foreach (var attribute in new[] { "taggroups", "add-taggroups" })
            {
                _listed.AddRange(FisXml.List((string?)node.Attribute(attribute)).Select(g => (id, g)));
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

    private HashSet<string> Sources(string id, HashSet<string> seen)
    {
        var sources = new HashSet<string>(StringComparer.Ordinal);
        if (!seen.Add(id))
        {
            return sources;
        }
        sources.UnionWith(_listed.Where(l => l.Group == id).SelectMany(l => _tabs[l.Tab].Sources));
        foreach (var parent in _groups.Values.Where(g => g.Groups.Contains(id)))
        {
            sources.UnionWith(Sources(parent.Id, seen));
        }
        return sources;
    }
}
