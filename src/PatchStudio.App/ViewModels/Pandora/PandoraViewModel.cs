// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.Pandora;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

using PatchStudio.ViewModels.Tools;
namespace PatchStudio.ViewModels.Pandora;

/// <summary>Sets which behavior patches a Pandora layer applies, and in what order.</summary>
internal sealed class PandoraViewModel : ReactiveObject
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    private readonly IReadOnlyList<BehaviorPatch> _patches;
    private readonly BehaviorPatching _before;
    private readonly (BehaviorPatching Patching, string Mod)? _theirs;

    /// <param name="patches">The modlist's patches, by name.</param>
    /// <param name="patching">Which the layer applies so far.</param>
    /// <param name="theirs">Which the modlist's author applies, and the mod that tells; null when nothing does.</param>
    /// <param name="outputs">The modlist's mods that hold another Pandora output.</param>
    public PandoraViewModel(IReadOnlyList<BehaviorPatch> patches, BehaviorPatching patching, (BehaviorPatching Patching, string Mod)? theirs, IReadOnlyList<string> outputs)
    {
        (_patches, _before, _theirs) = (patches, patching, theirs);
        Outputs = outputs.Count == 0 ? null : Formats.Format(Formats.PandoraOutputs, Punctuation.List(outputs));
        Show(patching);
        Rows.CollectionChanged += (_, _) => this.RaisePropertyChanged(nameof(OrderDiffers));
        bool CanMove(int by) => Selected is { } row && Rows.IndexOf(row) + by is var to && to >= 0 && to < Rows.Count;
        var at = this.WhenAnyValue(v => v.Selected).Select(_ => Unit.Default)
            .Merge(Observable.FromEventPattern<System.Collections.Specialized.NotifyCollectionChangedEventArgs>(Rows, nameof(Rows.CollectionChanged)).Select(_ => Unit.Default));
        MoveUp = ReactiveCommand.Create(() => Move(-1), at.Select(_ => CanMove(-1)));
        MoveDown = ReactiveCommand.Create(() => Move(1), at.Select(_ => CanMove(1)));
        SortByName = ReactiveCommand.Create(() => Show(Patching with { Order = null }));
        UseTheirs = ReactiveCommand.Create(() => Show(_theirs?.Patching ?? BehaviorPatching.Default));
    }

    /// <summary>The patches, first applied first.</summary>
    public ObservableCollection<BehaviorPatchRow> Rows { get; } = [];

    public BehaviorPatchRow? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool IsEmpty => _patches.Count == 0;

    /// <summary>Says that other mods hold Pandora's output too; null for none.</summary>
    public string? Outputs { get; }

    public bool HasTheirs => _theirs is not null;

    /// <summary>Says that the order is another than the modlist's author has; null when it is not.</summary>
    public string? OrderDiffers =>
        _theirs is { } theirs && !Rows.Select(r => r.Code).SequenceEqual(BehaviorPatches.Ordered(_patches, theirs.Patching).Select(p => p.Code), StringComparer.OrdinalIgnoreCase)
            ? Formats.Format(Formats.PandoraOrderDiffers, theirs.Mod) : null;

    public ReactiveCommand<Unit, Unit> MoveUp { get; }

    public ReactiveCommand<Unit, Unit> MoveDown { get; }

    public ReactiveCommand<Unit, Unit> SortByName { get; }

    public ReactiveCommand<Unit, Unit> UseTheirs { get; }

    /// <summary>What it comes to; patches the modlist no longer has stay as they were set.</summary>
    public BehaviorPatching Patching
    {
        get
        {
            var known = _patches.Select(p => p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return new()
            {
                Off = [.. _before.Off.Where(c => !known.Contains(c)), .. Rows.Where(r => !r.IsOn).Select(r => r.Code)],
                Order = Order(),
            };
        }
    }

    private IReadOnlyList<string>? Order()
    {
        var codes = Rows.Select(r => r.Code).ToList();
        bool Same(BehaviorPatching patching) => BehaviorPatches.Ordered(_patches, patching).Select(p => p.Code).SequenceEqual(codes, StringComparer.OrdinalIgnoreCase);
        return Same(BehaviorPatching.Default) ? null : Same(_before) ? _before.Order : codes;
    }

    private void Move(int by)
    {
        if (Selected is { } row && Rows.IndexOf(row) is var from && from + by >= 0 && from + by < Rows.Count)
        {
            Rows.Move(from, from + by);
            Selected = row;
        }
    }

    private void Show(BehaviorPatching patching)
    {
        var selected = Selected?.Code;
        var off = patching.Off.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var theirs = _theirs?.Patching.Off.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Rows.Clear();
        foreach (var patch in BehaviorPatches.Ordered(_patches, patching))
        {
            Rows.Add(new(patch, _theirs is { } of ? (!theirs!.Contains(patch.Code), of.Mod) : null) { IsOn = !off.Contains(patch.Code) });
        }
        Selected = Rows.FirstOrDefault(r => r.Code == selected);
    }
}
