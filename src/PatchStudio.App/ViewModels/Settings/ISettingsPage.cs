// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;

namespace PatchStudio.ViewModels.Settings;

/// <summary>A page of the settings dialog, editing a working copy of its settings until applied.</summary>
internal interface ISettingsPage : INotifyPropertyChanged
{
    /// <summary>The page's name in the dialog's list of pages.</summary>
    string Title { get; }

    /// <summary>Whether the page holds changes not yet applied.</summary>
    bool IsDirty { get; }

    /// <summary>What to ask the user before the page's changes are kept; null for nothing.</summary>
    Task<Confirmation?> AskFirstAsync() => Task.FromResult<Confirmation?>(null);

    /// <summary>Keeps the page's changes.</summary>
    /// <returns>Why they could not be kept; null once they are.</returns>
    string? Apply();
}
