// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Settings;

/// <summary>A settings page whose settings have defaults to go back to.</summary>
internal interface IDefaultsPage : ISettingsPage
{
    /// <summary>Whether the page's working copy holds the defaults.</summary>
    bool IsDefault { get; }

    /// <summary>Puts the defaults in the page's working copy, to keep once applied.</summary>
    void RestoreDefaults();
}
