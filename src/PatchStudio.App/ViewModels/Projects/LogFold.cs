// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Whether the busy card's log is unfolded.</summary>
internal sealed class LogFold : ReactiveObject
{
    /// <summary>The app's own, kept while it runs.</summary>
    public static LogFold App { get; } = new();

    public bool Open
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
