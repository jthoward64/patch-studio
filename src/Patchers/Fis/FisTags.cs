// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Patchers.Fis;

/// <summary>FallUI's tags, merged across tag configuration files in load order as its <c>readTags</c> merges them.</summary>
internal sealed class FisTags
{
    private readonly Dictionary<string, FisTagDefinition> _tags = [with(StringComparer.Ordinal)];
    private readonly List<string> _order = [];
    private readonly Dictionary<string, string> _libraries = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _lateGroups = [with(StringComparer.Ordinal)];

    /// <summary>Every tag, in the order first defined.</summary>
    public IEnumerable<FisTagDefinition> All => _order.Select(k => _tags[k]);

    /// <summary>Taggroups tags were added to by <c>addto-taggroup</c> or <c>category</c>, by tag.</summary>
    public IReadOnlyDictionary<string, string> LateGroups => _lateGroups;

    public FisTagDefinition? Get(string keyword) => _tags.GetValueOrDefault(keyword);

    /// <summary>The SWF, relative to the data folder, that FallUI loads an icon class from: the last to name it.</summary>
    public string? Library(string iconClass) => _libraries.GetValueOrDefault(iconClass);

    /// <summary>Merges a <c>&lt;TagConfiguration&gt;</c> file's tags.</summary>
    public void Read(XElement configuration)
    {
        foreach (var tags in configuration.Elements("tags"))
        {
            if ((string?)tags.Attribute("iconLibraryFile") is { Length: > 0 } file)
            {
                foreach (var tag in tags.Elements("tag"))
                {
                    Read(tag, "Interface/" + file.Replace('\\', '/'));
                }
            }
        }
    }

    private void Read(XElement tag, string library)
    {
        var keyword = (string?)tag.Attribute("keyword") ?? "";
        if (keyword.Length == 0)
        {
            return;
        }
        if (tag.Attribute("addto-taggroup") is { } addTo)
        {
            _lateGroups[keyword] = addTo.Value;
        }
        if ((string?)tag.Attribute("category") is { Length: > 0 } category)
        {
            _lateGroups[keyword] = category;
        }
        var subIcon = (string?)tag.Attribute("subicon");
        if (!_tags.TryGetValue(keyword, out var existing))
        {
            if ((string?)tag.Attribute("icon") is not { Length: > 0 } icon)
            {
                return;
            }
            Register(icon, library);
            if (!string.IsNullOrEmpty(subIcon))
            {
                Register(subIcon, library);
            }
            _tags[keyword] = new FisTagDefinition(
                keyword, icon, string.IsNullOrEmpty(subIcon) ? null : subIcon, FisXml.List((string?)tag.Attribute("colorname")), Hides(tag));
            _order.Add(keyword);
            return;
        }
        var updated = existing;
        if ((string?)tag.Attribute("icon") is { } newIcon)
        {
            Register(newIcon, library);
            updated = updated with { IconClass = newIcon, SubIcon = null };
        }
        if (tag.Attribute("hidetag") is not null)
        {
            updated = updated with { HideTag = Hides(tag) };
        }
        if (subIcon is not null)
        {
            if (subIcon.Length > 0)
            {
                Register(subIcon, library);
            }
            updated = updated with { SubIcon = subIcon.Length > 0 ? subIcon : null };
        }
        if ((string?)tag.Attribute("colorname") is { } colors)
        {
            updated = updated with { ColorNames = FisXml.List(colors) };
        }
        _tags[keyword] = updated;
    }

    private void Register(string iconClass, string library) => _libraries[iconClass] = library;

    private static bool Hides(XElement tag) => (string?)tag.Attribute("hidetag") != "false";
}
