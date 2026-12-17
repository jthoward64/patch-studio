// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Models;

/// <summary>A panel showing one record at a time, the focused one unless pinned to the one it shows.</summary>
internal interface IRecordPanel : INotifyPropertyChanged, IDisposable
{
    /// <summary>Whether the panel is in view; records shown while it is not are read once it is.</summary>
    bool IsShown { get; set; }

    /// <summary>Whether it keeps showing its record while others are focused.</summary>
    bool IsPinned { get; set; }

    void Show(RecordKind kind, RecordSummary record);

    /// <summary>Shows the record as the modlist read again has it, also out of view; nothing when null.</summary>
    void Move((RecordKind Kind, RecordSummary Record)? shown);
}
