// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PatchStudio.Patchers.Fis;

/// <summary>A container tab: taggroups shown together for items of the game's inventory categories in <see cref="Sources"/>.</summary>
internal sealed partial class FisTab(string id) : FisTaggroup(id)
{
    /// <summary>The <c>src</c> categories, such as <c>WEAPONS</c> or <c>ALL</c>.</summary>
    public IReadOnlyList<string> Sources { get; private set; } = [];

    public override void Update(XElement node)
    {
        base.Update(node);
        if (node.Attribute("src") is { } src)
        {
            Sources = [.. Filter().Matches(src.Value).Select(m => m.Value)];
        }
    }

    // FallUI's XMLHelper pattern
    [GeneratedRegex(@"WEAPONS|APPAREL|AID|MISC|JUNK|MODS|AMMO|ALL|FAVS|\d+")]
    private static partial Regex Filter();
}
