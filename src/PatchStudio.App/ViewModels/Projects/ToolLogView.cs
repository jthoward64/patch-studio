// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Resources;
using PatchStudio.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A run's log as the busy card shows it, read again at most every <see cref="Refresh"/>.</summary>
internal sealed class ToolLogView : ReactiveObject, IDisposable
{
    /// <summary>How often what it shows is read again while lines come.</summary>
    public static readonly TimeSpan Refresh = TimeSpan.FromMilliseconds(250);

    private readonly LogFold _fold;
    private readonly CompositeDisposable _subscriptions;

    /// <param name="log">The log.</param>
    /// <param name="fold">Whether it is unfolded.</param>
    /// <param name="ui">Where it is shown.</param>
    public ToolLogView(ToolLog log, LogFold fold, IScheduler ui)
    {
        (Source, _fold) = (log, fold);
        Show();
        _subscriptions =
        [
            Observable.FromEventPattern(h => log.Added += h, h => log.Added -= h).Sample(Refresh, ui).Subscribe(_ => Show()),
            fold.WhenAnyValue(f => f.Open).Skip(1).Subscribe(_ =>
            {
                this.RaisePropertyChanged(nameof(Open));
                this.RaisePropertyChanged(nameof(Folded));
            }),
        ];
    }

    /// <summary>The log it shows.</summary>
    public ToolLog Source { get; }

    /// <summary>The newest line; null before the first.</summary>
    public string? Newest
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Folded));
        }
    }

    /// <summary>The newest line while it is folded; null while it is open.</summary>
    public string? Folded => Open ? null : Newest;

    /// <summary>The lines kept, one a line.</summary>
    public string Text
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>What each short name in it stands for; empty when it names no folder.</summary>
    public string Legend
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Whether it is unfolded, for every run's alike.</summary>
    public bool Open
    {
        get => _fold.Open;
        set => _fold.Open = value;
    }

    public void Dispose() => _subscriptions.Dispose();

    private void Show()
    {
        var (lines, folders) = (Source.Lines, Source.Folders);
        Text = string.Join("\n", lines.Select(l => ToolLogText.Short(l, folders)));
        Newest = lines.Count == 0 ? null : ToolLogText.Short(lines[^1], folders);
        Legend = ToolLogText.Legend(folders);
    }
}
