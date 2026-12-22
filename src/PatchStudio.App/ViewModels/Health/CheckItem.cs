// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>A check's line.</summary>
internal sealed class CheckItem(CheckRowViewModel row) : HealthGroupItem(row.Name)
{
    public CheckRowViewModel Row
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Said();
        }
    } = row;

    public CheckProgress Progress
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsRunning));
            this.RaisePropertyChanged(nameof(CanStart));
            Said();
        }
    }

    public bool IsRunning => Progress == CheckProgress.Running;

    public bool CanStart => Progress == CheckProgress.None;

    /// <summary>What it is doing, or that it has not run; null when it has run and is doing nothing.</summary>
    public string? Status => Progress switch
    {
        CheckProgress.Running => Strings.HealthRunning,
        CheckProgress.Waiting => Strings.HealthWaiting,
        _ => Row.HasRun ? null : Strings.HealthNotRun,
    };

    /// <summary>What it is doing, else what it last said.</summary>
    public string Text => Status ?? Row.Text;

    private void Said()
    {
        this.RaisePropertyChanged(nameof(Status));
        this.RaisePropertyChanged(nameof(Text));
    }
}
