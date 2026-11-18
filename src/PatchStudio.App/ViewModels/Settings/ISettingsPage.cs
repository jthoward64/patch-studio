// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Settings;

/// <summary>A page of the settings dialog.</summary>
internal interface ISettingsPage
{
    /// <summary>The page's name in the dialog's list of pages.</summary>
    string Title { get; }
}
