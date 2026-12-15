// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>MCM settings as the player left them.</summary>
internal sealed class FisMcm(IModlistContext modlist)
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
}
