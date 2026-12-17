// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using PatchStudio.ViewModels.Workspaces;

namespace PatchStudio.ViewModels.Models;

/// <summary>A panel showing one subject at a time, the focused one unless pinned to the one it shows.</summary>
internal interface ISubjectPanel : INotifyPropertyChanged, IDisposable
{
    /// <summary>Whether the panel is in view; subjects shown while it is not are read once it is.</summary>
    bool IsShown { get; set; }

    /// <summary>Whether it keeps showing its subject while others are focused.</summary>
    bool IsPinned { get; set; }

    /// <summary>Shows the subject, or nothing when null.</summary>
    void Show(ISubject? subject);

    /// <summary>Shows the subject as the modlist read again has it, also out of view; nothing when null.</summary>
    void Move(ISubject? shown);
}
