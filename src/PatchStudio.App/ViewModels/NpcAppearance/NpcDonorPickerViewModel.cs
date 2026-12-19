// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>Which other NPC's face an NPC takes, picked from every NPC's face as each plugin gives it.</summary>
internal sealed class NpcDonorPickerViewModel : ReactiveObject, IDisposable
{
    private readonly IReadOnlyList<NpcDonorRow> _all;
    private readonly CompositeDisposable _subscriptions = [];

    /// <param name="npc">The name of the NPC taking the face.</param>
    /// <param name="faces">The faces it can take.</param>
    /// <param name="formName">Names races.</param>
    public NpcDonorPickerViewModel(string npc, IEnumerable<NpcDonor> faces, Func<FormKey, string> formName)
    {
        Title = Formats.Format(Formats.NpcFaceFromTitle, npc);
        _all = [.. faces.Select(f => new NpcDonorRow(f, formName(f.Race))).OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(r => r.Plugin, StringComparer.OrdinalIgnoreCase)];
        Rows = _all;
        _subscriptions.Add(this.WhenAnyValue(p => p.Search).Skip(1).Throttle(TimeSpan.FromMilliseconds(200)).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(Narrow));
    }

    public string Title { get; }

    /// <summary>Narrows the faces by name, Editor ID, plugin or mod.</summary>
    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public IReadOnlyList<NpcDonorRow> Rows
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Summary));
        }
    }

    public string Summary => Formats.Format(Formats.NpcFacesSummary, Rows.Count);

    public NpcDonorRow? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Narrow(string search)
    {
        var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Rows = words.Length == 0 ? _all : [.. _all.Where(r => r.Matches(words))];
        if (Selected is { } selected && !Rows.Contains(selected))
        {
            Selected = null;
        }
    }

    public void Dispose() => _subscriptions.Dispose();
}
