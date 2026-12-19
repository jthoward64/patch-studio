// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Settings;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.Health;

/// <summary>This computer as health checks see it; the folder helper PatchStudio excluded from Microsoft Defender is kept in the user's settings.</summary>
/// <param name="settings">Where the excluded helper is kept.</param>
/// <param name="defenderScans">Asks whether Defender scans files as they are opened; asked once.</param>
/// <param name="exclude">Has Defender leave a program alone, asking the user; whether it does now.</param>
internal sealed class Machine(GuiSettings settings, Func<bool> defenderScans, Func<string, Task<bool>> exclude) : IMachine
{
    private readonly Lazy<bool> _scans = new(defenderScans);

    public string FolderHelper => ModlistFolder.Helper;

    public bool DefenderScans => _scans.Value;

    public bool FolderHelperExcluded => string.Equals(settings.ExcludedHelper, FolderHelper, StringComparison.OrdinalIgnoreCase);

    public static Machine Of(GuiSettings settings) => new(settings, Defender.Scans, Defender.ExcludeAsync);

    /// <summary>Has Defender leave the folder helper alone, asking the user, and keeps it once it does.</summary>
    /// <returns>Whether it does now.</returns>
    public async Task<bool> ExcludeHelperAsync()
    {
        var helper = FolderHelper;
        if (!await exclude(helper).ConfigureAwait(true))
        {
            return false;
        }
        settings.ExcludedHelper = helper;
        settings.Save();
        return true;
    }
}
