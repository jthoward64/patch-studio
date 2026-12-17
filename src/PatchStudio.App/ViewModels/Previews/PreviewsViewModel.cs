// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Previews;

/// <summary>What the focused record is, then how installed mods will show it in game.</summary>
internal sealed class PreviewsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)?> _requests = new();

    /// <param name="read">The previews of a record.</param>
    /// <param name="files">Reads icons.</param>
    public PreviewsViewModel(Func<RecordKind, RecordSummary, Task<RecordPreviews>> read, IconFiles files)
    {
        _subscriptions.Add(_requests.Requests.Do(_ => Working = true).Latest(async (r, _) => r is var (kind, record) ? await read(kind, record).ConfigureAwait(false) : null).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            Working = false;
            var shown = a.Result?.Shown ?? [];
            // the record's card first, its keywords last, as their list can be long
            List<ShownPreview> cards = [.. shown];
            if (a.Result?.Record is { } record)
            {
                cards.Insert(0, record);
            }
            if (a.Result?.Keywords is { } keywords)
            {
                cards.Add(keywords);
            }
            Previews = [.. cards.Select(s => new PreviewViewModel(s, files))];
            Message = ProblemText.Optional(a.Error) ?? (shown.Count > 0 ? null : a.Result is not { } read ? Strings.InspectorEmpty : read.Covered ? Strings.PreviewsNone : Strings.PreviewsNoneForKind);
        }));
    }

    public IReadOnlyList<PreviewViewModel> Previews
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether the focused record is being read.</summary>
    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why nothing is shown.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.InspectorEmpty;

    /// <summary>Whether the panel is in view; records focused while it is not are read once it is.</summary>
    public bool IsShown
    {
        get => _requests.IsShown;
        set => _requests.IsShown = value;
    }

    public void Show(RecordKind kind, RecordSummary record) => _requests.Request((kind, record));

    /// <summary>Shows the record as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move((RecordKind Kind, RecordSummary Record)? shown) => _requests.Again(shown);

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }
}
