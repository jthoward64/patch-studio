// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.LipSync;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.LipSync;

/// <summary>Sets which mods' voice files a LipGenerator layer makes lip data for.</summary>
internal sealed class LipViewModel : ReactiveObject
{
    private readonly IReadOnlyList<string> _others;
    private readonly bool _own;

    /// <param name="mods">The mods with voice files that have none.</param>
    /// <param name="game">What the game is called.</param>
    /// <param name="own">How many files the project's own layers made for lines; null when none of them makes any.</param>
    /// <param name="before">What the layer has so far; null for a new one, which starts with every mod but not with the game's own files.</param>
    public LipViewModel(IReadOnlyList<LipMod> mods, string game, int? own, LipChoices? before)
    {
        Rows = [.. mods.Select(m => new LipModRow(m, game, before?.Mods.Contains(m.Name) ?? !m.IsGame))];
        _own = before?.Own ?? false;
        if (own is { } files)
        {
            Own = new LipOwnRow(files, before?.Own ?? true);
            Own.WhenAnyValue(o => o.IsOn).Subscribe(_ => Recount());
        }
        // kept for when they have such files again
        _others = [.. before?.Mods.Except(Rows.Where(r => r.CanBeOn).Select(r => r.Key), StringComparer.OrdinalIgnoreCase) ?? []];
        All = ReactiveCommand.Create(() => Turn(true));
        None = ReactiveCommand.Create(() => Turn(false));
        Observable.Merge(Rows.Select(r => r.WhenAnyValue(m => m.IsOn))).Subscribe(_ => Recount());
    }

    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    public IReadOnlyList<LipModRow> Rows { get; }

    /// <summary>The project's own layers' files; null when none of them makes any.</summary>
    public LipOwnRow? Own { get; }

    public bool IsEmpty => Rows.Count == 0 && Own is null;

    /// <summary>How many files the ticked mods come to.</summary>
    public string Total => Formats.Format(Formats.LipsTotal, Rows.Where(r => r.IsOn).Sum(r => r.Files) + (Own is { IsOn: true } own ? own.Files : 0));

    public bool HasAny => Rows.Any(r => r.IsOn) || Own is { IsOn: true };

    public ReactiveCommand<Unit, Unit> All { get; }

    public ReactiveCommand<Unit, Unit> None { get; }

    /// <summary>What it comes to.</summary>
    public LipChoices Choices => new() { Mods = Rows.Where(r => r.IsOn).Select(r => r.Key).Concat(_others).ToHashSet(), Own = Own?.IsOn ?? _own };

    private void Recount()
    {
        this.RaisePropertyChanged(nameof(Total));
        this.RaisePropertyChanged(nameof(HasAny));
    }

    private void Turn(bool on)
    {
        Own?.IsOn = on;
        foreach (var row in Rows.Where(r => r.CanBeOn))
        {
            row.IsOn = on;
        }
    }
}
