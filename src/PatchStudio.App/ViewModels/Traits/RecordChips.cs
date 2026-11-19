// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reactive;
using System.Text;
using System.Windows.Input;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>What the selected records hold of something, such as biped slots, as chips, and a search to add more.</summary>
/// <param name="name">What the section is called.</param>
internal abstract class RecordChips(string name) : ReactiveObject, ISkippable
{
    public string Name => name;

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record can hold any.</summary>
    public bool Applies
    {
        get;
        protected set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public abstract IEnumerable<RecordChip> Chips { get; }

    public abstract IEnumerable<ChipOption> Choices { get; }

    /// <summary>Always none; picking a choice adds it.</summary>
    public abstract ChipOption? Adding { get; set; }

    /// <summary>Makes a chip's <see cref="RecordChip.Remove"/> or <see cref="RecordChip.Fill"/>.</summary>
    public abstract ICommand ChangeCommand { get; }
}

/// <param name="name">What the section is called.</param>
/// <param name="removeNamed">What taking a chip off is called, the chip's label in place of <c>{0}</c>.</param>
/// <param name="giveNamed">What giving a chip to the rest is called, the chip's label in place of <c>{0}</c>.</param>
/// <param name="set">Gives the selected records something, or takes it off them.</param>
/// <param name="tip">Explains a label, for chips and choices; null for no tips.</param>
internal sealed class RecordChips<TSlot>(string name, string removeNamed, string giveNamed, Func<ChipChange<TSlot>, Task> set, Func<string, string?>? tip = null)
    : RecordChips(name)
    where TSlot : notnull
{
    private readonly CompositeFormat _removeNamed = CompositeFormat.Parse(removeNamed);
    private readonly CompositeFormat _giveNamed = CompositeFormat.Parse(giveNamed);
    private readonly ObservableCollection<RecordChip<TSlot>> _chips = [];
    private readonly ObservableCollection<ChipOption<TSlot>> _choices = [];

    public ReactiveCommand<ChipChange<TSlot>, Unit> Change { get; } = ReactiveCommand.CreateFromTask(set);

    /// <summary>Updated in place, keeping chips that still match.</summary>
    public override IReadOnlyList<RecordChip<TSlot>> Chips => _chips;

    /// <summary>Updated in place, keeping choices that still match.</summary>
    public override IReadOnlyList<ChipOption<TSlot>> Choices => _choices;

    public override ChipOption? Adding
    {
        get => null;
        set
        {
            if (value is ChipOption<TSlot> option)
            {
                Change.Run(new ChipChange<TSlot>(option.Slot, true));
            }
            this.RaisePropertyChanged();
        }
    }

    public override ICommand ChangeCommand => Change;

    /// <param name="applies">Whether any selected record can hold any.</param>
    /// <param name="chips">What the records hold, in order, each with whether only some hold it.</param>
    /// <param name="choices">What none of them holds, in order.</param>
    public void Show(bool applies, IEnumerable<(TSlot Slot, string Label, bool Partial)> chips, IEnumerable<(TSlot Slot, string Label)> choices)
    {
        Applies = applies;
        CollectionSync.To(_chips, Kept(_chips, chips.Select(c => new RecordChip<TSlot>(c.Slot, c.Label, c.Partial, Named(_removeNamed, c.Label), Named(_giveNamed, c.Label), tip?.Invoke(c.Label)))));
        CollectionSync.To(_choices, Kept(_choices, choices.Select(c => new ChipOption<TSlot>(c.Slot, c.Label, tip?.Invoke(c.Label)))));
    }

    // the items already shown in place of equal new ones, so they keep their controls
    private static List<TItem> Kept<TItem>(IEnumerable<TItem> shown, IEnumerable<TItem> wanted)
        where TItem : class
    {
        var old = new Dictionary<TItem, TItem>();
        foreach (var item in shown)
        {
            old.TryAdd(item, item);
        }
        return [.. wanted.Select(w => old.GetValueOrDefault(w) ?? w)];
    }

    private static string Named(CompositeFormat format, string label) => string.Format(CultureInfo.CurrentCulture, format, label);
}
