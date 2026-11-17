// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Patchers.Fis;

/// <summary>A FIS taggroup or container tab as its definitions in load order leave it.</summary>
internal class FisTaggroup(string id)
{
    public string Id => id;

    /// <summary>The tag whose icon stands for it.</summary>
    public string? IconTag { get; private set; }

    /// <summary>Its raw name, such as <c>«${Pistols}»</c> or <c>$Ammo</c>.</summary>
    public string? Name { get; private set; }

    /// <summary>The taggroups it holds, in order.</summary>
    public List<string> Groups { get; } = [];

    /// <summary>The tags it holds directly, in order.</summary>
    public List<string> Tags { get; } = [];

    /// <summary>Applies a later definition with the same id.</summary>
    public virtual void Update(XElement node)
    {
        if (node.Attribute("icontag") is { } icon)
        {
            IconTag = icon.Value;
        }
        if (node.Attribute("name") is { } name)
        {
            Name = name.Value;
        }
        Edit(Groups, node, "taggroups", "remove-taggroups", "add-taggroups");
        Edit(Tags, node, "tags", "remove-tags", "add-tags");
    }

    private static void Edit(List<string> list, XElement node, string replace, string remove, string add)
    {
        if (node.Attribute(replace) is { } all)
        {
            list.Clear();
            list.AddRange(FisXml.List(all.Value));
        }
        foreach (var item in FisXml.List((string?)node.Attribute(remove)))
        {
            list.Remove(item);
        }
        list.AddRange(FisXml.List((string?)node.Attribute(add)).Where(item => !list.Contains(item)).Distinct());
    }
}
