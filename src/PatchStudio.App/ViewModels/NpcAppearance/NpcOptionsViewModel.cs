// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>The faces the NPC in focus can take, and choosing among them.</summary>
internal sealed class NpcOptionsViewModel : ReactiveObject, IDisposable
{
    /// <param name="change">Changes the layer's choices, as one undo step.</param>
    /// <param name="forAll">Chooses an option's mod for every NPC it gives a face.</param>
    /// <param name="borrow">Asks which other NPC's face an NPC takes, and gives it that.</param>
    /// <param name="readOnly">Whether the layer cannot be changed.</param>
    public NpcOptionsViewModel(Action<Func<NpcFaceChoices, NpcFaceChoices>> change, Action<NpcOptionRow> forAll, Action<NpcRow> borrow, bool readOnly)
    {
        var can = this.WhenAnyValue(o => o.Npc, (NpcRow? npc) => !readOnly && npc is not null);
        Choose = ReactiveCommand.Create<NpcOptionRow?>(
            row =>
            {
                // another NPC's face is chosen already when it is listed
                if ((row ?? Selected) is { Donor: null } chosen && Npc is { } npc)
                {
                    change(f => NpcChoosing.Choose(f, npc.Npc.Npc, chosen.Option));
                }
            },
            can);
        LeaveToLoadOrder = ReactiveCommand.Create(
            () =>
            {
                if (Npc is { } npc)
                {
                    change(f => NpcChoosing.Unchoose(f, npc.Npc.Npc));
                }
            },
            can);
        ChooseFromAnother = ReactiveCommand.Create(
            () =>
            {
                if (Npc is { } npc)
                {
                    borrow(npc);
                }
            },
            can);
        ChooseForAll = ReactiveCommand.Create<NpcOptionRow?>(
            row =>
            {
                if ((row ?? Selected) is { } chosen)
                {
                    forAll(chosen);
                }
            },
            can);
    }

    /// <summary>The NPC in focus; null for none.</summary>
    public NpcRow? Npc
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Title));
        }
    }

    public string Title => Npc is { } npc ? Formats.Format(Formats.NpcOptionsOf, npc.Name) : Strings.NpcNoneFocused;

    /// <summary>Its faces, alike ones together.</summary>
    public IReadOnlyList<NpcOptionRow> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public NpcOptionRow? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!_showing)
            {
                Picked = value;
            }
        }
    }

    /// <summary>The row the user picked for the NPC shown, which the side panels then show; null until one is picked.</summary>
    public NpcOptionRow? Picked
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    // set while the rows are filled, which leaves what the user picked alone
    private bool _showing;

    /// <summary>Gives the NPC the row's face, or the selected one's.</summary>
    public ReactiveCommand<NpcOptionRow?, Unit> Choose { get; }

    /// <summary>Takes back the face chosen for the NPC.</summary>
    public ReactiveCommand<Unit, Unit> LeaveToLoadOrder { get; }

    /// <summary>Gives the NPC another NPC's face, asking which.</summary>
    public ReactiveCommand<Unit, Unit> ChooseFromAnother { get; }

    /// <summary>Gives every NPC the row's mod gives a face that mod's face.</summary>
    public ReactiveCommand<NpcOptionRow?, Unit> ChooseForAll { get; }

    /// <summary>Shows an NPC's faces, keeping the selected one where it still is.</summary>
    /// <param name="npc">The NPC; null for none.</param>
    /// <param name="faces">The layer's choices.</param>
    /// <param name="facesOnly">Whether fixes to head parts and tints are left out.</param>
    /// <param name="npcs">The modlist's NPCs, naming races and the NPCs whose faces others take.</param>
    public void Show(NpcRow? npc, NpcFaceChoices faces, bool facesOnly, ModlistNpcs npcs)
    {
        var same = Npc == npc;
        var (plugin, donor) = same ? (Selected?.Option.Plugin, Selected?.Donor) : default;
        var picked = same ? Picked : null;
        Npc = npc;
        Rows = npc is null ? [] : NpcOptionRow.Of(npc.Npc, faces.Chosen.GetValueOrDefault(npc.Npc.Npc), facesOnly, npcs);
        _showing = true;
        Selected = Rows.FirstOrDefault(r => r.Donor == donor && r.Alike.Any(o => o.Plugin == plugin)) ?? Rows.FirstOrDefault(r => r.IsChosen || r.IsLoadOrders);
        _showing = false;
        Picked = picked is null ? null : Rows.FirstOrDefault(r => r.From == picked.From && r.Alike.Any(o => o.Plugin == picked.Option.Plugin));
    }

    public void Dispose()
    {
        Choose.Dispose();
        LeaveToLoadOrder.Dispose();
        ChooseFromAnother.Dispose();
        ChooseForAll.Dispose();
    }
}
