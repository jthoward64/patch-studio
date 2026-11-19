// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>MCM settings at the values their mods ship, and FallUI's <c>when</c> conditions over them.</summary>
internal sealed partial class FisMcm(IModlistContext modlist)
{
    private readonly Dictionary<string, IniValues?> _defaults = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The setting's shipped value from <c>MCM/Config/&lt;mod&gt;/settings.ini</c>.</summary>
    public string? Get(string mod, string section, string key)
    {
        if (!_defaults.TryGetValue(mod, out var ini))
        {
            _defaults[mod] = ini = IniValues.Open(modlist, $"MCM/Config/{mod}/settings.ini");
        }
        return ini?.Get(section, key);
    }

    /// <summary>Whether a <c>when</c> condition holds; an absent one does, and one FallUI cannot match does not.</summary>
    public bool When(string? condition)
    {
        if (string.IsNullOrEmpty(condition))
        {
            return true;
        }
        if (Condition().Match(condition) is not { Success: true } match)
        {
            return false;
        }
        return int.TryParse(Get(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            && int.TryParse(match.Groups[4].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var expected) && value == expected;
    }

    // FallUI's own pattern, from XmlParserBase, where AS3 reads \d as [0-9]
    [GeneratedRegex(@"^mcmini:([a-zA-Z0-9_\-.]+):([a-zA-Z0-9_\-.]+):((?:[bsfi])[a-zA-Z0-9_\-.]+)==([0-9]+)$")]
    private static partial Regex Condition();
}
