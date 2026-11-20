// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>MCM settings as the player left them, and FallUI's <c>when</c> conditions over them.</summary>
internal sealed partial class FisMcm(IModlistContext modlist)
{
    private readonly Dictionary<string, (IniValues? User, IniValues? Shipped)> _files = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The setting from the player's <c>MCM/Settings/&lt;mod&gt;.ini</c>, else as shipped in <c>MCM/Config/&lt;mod&gt;/settings.ini</c>.</summary>
    public string? Get(string mod, string section, string key)
    {
        if (!_files.TryGetValue(mod, out var files))
        {
            _files[mod] = files = (IniValues.Open(modlist, $"MCM/Settings/{mod}.ini"), IniValues.Open(modlist, $"MCM/Config/{mod}/settings.ini"));
        }
        return files.User?.Get(section, key) ?? files.Shipped?.Get(section, key);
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
