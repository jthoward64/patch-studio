// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The name, name tags and fields the user sets by hand on the selected records.</summary>
internal sealed class RecordFieldsViewModel : ReactiveObject, IDisposable
{
    private readonly Func<ManualChange, Task<ManualEditStep>> _change;
    private readonly Func<FormKey, string> _name;
    private readonly List<(RecordField Kind, RecordFieldViewModel Field)> _numbers = [];

    /// <param name="change">Makes a change to the selection as one undo step; returns it, with the records no writer could express it on.</param>
    /// <param name="clear">Takes back the selection's manual Edits.</param>
    /// <param name="propertyUse">How the load order's object mods of the selection's type use a property name.</param>
    /// <param name="records">The records of a type.</param>
    /// <param name="name">A selected record's name, as the user knows it.</param>
    public RecordFieldsViewModel(
        Func<ManualChange, Task<ManualEditStep>> change, Func<Task> clear, Func<string, Task<ObjectModPropertyUse>> propertyUse, Func<RecordKind, Task<IReadOnlyList<RecordSummary>>> records,
        Func<FormKey, string> name)
    {
        (_change, _name) = (change, name);
        Name = Text(Strings.EditName, text => (r, p, _, w) => ManualEdits.SetName(r, p, text, w));
        Prefix = Text(Strings.EditPrefix, text => (r, p, _, w) => ManualEdits.SetTag(r, p, NameTagPosition.Prefix, text, w));
        Suffix = Text(Strings.EditSuffix, text => (r, p, _, w) => ManualEdits.SetTag(r, p, NameTagPosition.Suffix, text, w));
        Description = Text(Strings.EditDescription, text => (r, p, _, w) => ManualEdits.SetDescription(r, p, text, w));
        StatRanges = [.. Enum.GetValues<NpcStat>().Select(StatRange)];
        Numbers =
        [
            Number(RecordField.Weight),
            Number(RecordField.Value),
            Number(RecordField.ArmorRating),
            Number(RecordField.Damage),
            Number(RecordField.CritDamage),
            Number(RecordField.Speed),
            Number(RecordField.Reach),
            Number(RecordField.Stagger),
            Number(RecordField.RangeMin),
            Number(RecordField.RangeMax),
            Number(RecordField.ActionPointCost),
            Number(RecordField.CritChanceMult),
            Number(RecordField.CritDamageMult),
            Number(RecordField.BashDamage),
            Number(RecordField.WaterHeight),
            Number(RecordField.GlobalValue),
        ];
        Links =
        [
            Link(RecordLink.Location),
            Link(RecordLink.LightingTemplate),
            Link(RecordLink.ImageSpace),
            Link(RecordLink.Music),
            Link(RecordLink.AcousticSpace),
            Link(RecordLink.EncounterZone),
            Link(RecordLink.SkyRegion),
            Link(RecordLink.ParentLocation),
            Link(RecordLink.Ammo),
            Link(RecordLink.AttachPoint),
            Link(RecordLink.InstanceNamingRule),
            Link(RecordLink.WorkbenchKeyword),
            Link(RecordLink.CreatedObject),
            Link(RecordLink.NpcAmmoList),
            Link(RecordLink.BaseObject),
        ];
        Flags =
        [
            Flag(RecordFlagKind.HasWater),
            Flag(RecordFlagKind.CantTravelFromHere),
            Flag(RecordFlagKind.NoLodWater),
            Flag(RecordFlagKind.PublicArea),
            Flag(RecordFlagKind.HandChanged),
            Flag(RecordFlagKind.ShowSky),
            Flag(RecordFlagKind.UseSkyLighting),
            Flag(RecordFlagKind.HiddenFromInteriorCellList),
            Flag(RecordFlagKind.SunlightShadows),
            Flag(RecordFlagKind.DistantLodOnly),
            Flag(RecordFlagKind.PlayerFollowersCannotTravelHere),
            Flag(RecordFlagKind.InitiallyDisabled),
        ];
        Slots = new RecordChips<int>(Strings.EditSlots, Strings.SlotRemoveNamed, Strings.SlotGiveNamed, SetSlotAsync);
        AttachSlots = new RecordChips<FormKey>(Strings.EditAttachSlots, Strings.AttachSlotRemoveNamed, Strings.AttachSlotGiveNamed, SetAttachSlotAsync);
        Properties = new ObjectModPropertiesViewModel(ChangePropertyAsync, propertyUse, records);
        Clear = ReactiveCommand.CreateFromTask(clear, this.WhenAnyValue(f => f.HasManualEdits));
        Observable.Merge([Clear.ThrownExceptions, Slots.Change.ThrownExceptions, AttachSlots.Change.ThrownExceptions, Properties.Errors,
            Properties.Change.ThrownExceptions, Properties.Add.ThrownExceptions, Properties.Replace.ThrownExceptions, .. Links.Select(l => l.Set.ThrownExceptions), .. Flags.Select(f => f.Set.ThrownExceptions), .. new[] { Name, Prefix, Suffix, Description }.Concat(Numbers).Select(f => f.Commit.ThrownExceptions), .. StatRanges.Select(s => s.Commit.ThrownExceptions)])
            .Subscribe(e => Message = ProblemText.Of(e));
    }

    public bool HasSelection
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record has an Edit made by hand.</summary>
    public bool HasManualEdits
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public RecordFieldViewModel Name { get; }

    public RecordFieldViewModel Prefix { get; }

    public RecordFieldViewModel Suffix { get; }

    public RecordFieldViewModel Description { get; }

    /// <summary>A cell's location and other forms, a location's parent and a weapon's ammunition.</summary>
    public IReadOnlyList<RecordLinkViewModel> Links { get; }

    /// <summary>A cell's flags, and whether a placed reference starts disabled.</summary>
    public IReadOnlyList<RecordFlagViewModel> Flags { get; }

    /// <summary>Whether any selected record has a flag.</summary>
    public bool HasFlags
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public RecordChips<int> Slots { get; }

    /// <summary>The attach parent slots of Fallout 4 weapons, armor and object mods.</summary>
    public RecordChips<FormKey> AttachSlots { get; }

    /// <summary>The properties of Fallout 4 object mods.</summary>
    public ObjectModPropertiesViewModel Properties { get; }

    /// <summary>The fields typed in.</summary>
    public IEnumerable<ITypedField> TypedFields => [Name, Prefix, Suffix, Description, .. Numbers, .. StatRanges];

    /// <returns>The fields the selected records have whose label holds the text, each drawn on its own.</returns>
    public IEnumerable<object> Matching(string search)
    {
        bool Matches(string label) => label.Contains(search, StringComparison.CurrentCultureIgnoreCase);
        return
        [
            .. new HandEditField[] { Name, Prefix, Suffix, Description }.Concat(Links).Concat(Numbers).Where(f => f.Applies && Matches(f.Label)),
            .. new RecordChips[] { Slots, AttachSlots }.Where(c => c.Applies && Matches(c.Name)),
        ];
    }

    /// <summary>Weight, value, armor rating, a weapon's damage and other stats, and a cell's water height.</summary>
    public IReadOnlyList<RecordFieldViewModel> Numbers { get; }

    /// <summary>The ranges the selected NPCs' stats are rolled from, one per stat.</summary>
    public IReadOnlyList<StatRangeViewModel> StatRanges { get; }

    /// <summary>Whether an installed writer can give any selected record a stat range.</summary>
    public bool HasStatRanges
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why changes to the selected records may not show in game; null for no reason.</summary>
    public string? Warning
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the last change was not, or not wholly, made.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Clear { get; }

    /// <param name="state">What the selected records hold.</param>
    /// <param name="rolls">What the game rolls each of their stats from.</param>
    /// <param name="selected">Whether any are selected.</param>
    /// <param name="targets">The records each link the records have can hold.</param>
    /// <param name="attachPoints">The load order's attach point keywords.</param>
    public void Show(
        ManualState state, IReadOnlyDictionary<NpcStat, IReadOnlySet<StatRoll?>> rolls, bool selected, IReadOnlyDictionary<RecordLink, IReadOnlyList<LinkChoice>> targets,
        IReadOnlyList<RecordSummary> attachPoints)
    {
        HasSelection = selected;
        HasManualEdits = state.HasManualEdits;
        Name.Show(state.Nameable, Only(state.Names), state.Names.Count > 1);
        Prefix.Show(state.Nameable, Only(state.Prefixes), state.Prefixes.Count > 1);
        Suffix.Show(state.Nameable, Only(state.Suffixes), state.Suffixes.Count > 1);
        Description.Show(state.Describable, Only(state.Descriptions), state.Descriptions.Count > 1);
        foreach (var link in Links)
        {
            link.Show(state.Links.GetValueOrDefault(link.Link), targets.GetValueOrDefault(link.Link) ?? []);
        }
        foreach (var flag in Flags)
        {
            flag.Show(state.Flags.GetValueOrDefault(flag.Flag));
        }
        HasFlags = Flags.Any(f => f.Applies);
        Slots.Show(state.SlotRecords > 0,
            state.Slots.Where(s => s.Holding > 0).Select(s => (s.Slot, SlotLabel(s), s.Holding < state.SlotRecords)),
            state.Slots.Where(s => s.Holding == 0).Select(s => (s.Slot, SlotLabel(s))));
        var points = attachPoints.ToDictionary(a => a.FormKey, a => a.EditorId ?? a.FormKey.ToString());
        string Point(FormKey slot) => points.GetValueOrDefault(slot) ?? slot.ToString();
        AttachSlots.Show(state.AttachSlotRecords > 0,
            state.AttachParentSlots.OrderBy(s => Point(s.Key), StringComparer.OrdinalIgnoreCase).Select(s => (s.Key, Point(s.Key), s.Value < state.AttachSlotRecords)),
            attachPoints.Where(a => !state.AttachParentSlots.ContainsKey(a.FormKey)).OrderBy(a => Point(a.FormKey), StringComparer.OrdinalIgnoreCase).Select(a => (a.FormKey, Point(a.FormKey))));
        foreach (var (kind, field) in _numbers)
        {
            var values = state.Fields.GetValueOrDefault(kind);
            field.Show(values is not null, values is { Count: 1 } ? RecordLabels.Number(values.Single()) : null, values is { Count: > 1 });
        }
        foreach (var range in StatRanges)
        {
            var ranges = state.StatRanges.GetValueOrDefault(range.Stat) ?? new HashSet<StatRange?>();
            range.Show(state.StatRanged, ranges.Count == 1 ? ranges.Single() : null, ranges.Count > 1);
            range.ShowRolled(rolls.GetValueOrDefault(range.Stat) ?? new HashSet<StatRoll?>());
        }
        HasStatRanges = state.StatRanged;
    }

    /// <summary>Forgets why the last change was not made, once the selection moves on.</summary>
    public void ClearMessage()
    {
        Message = null;
        foreach (var item in (ISkippable[])[Name, Prefix, Suffix, Description, .. Numbers, .. Links, .. Flags, Slots, AttachSlots, Properties, .. StatRanges])
        {
            item.Skipped = null;
        }
    }

    public void Dispose() => Properties.Dispose();

    private RecordFieldViewModel Number(RecordField kind)
    {
        RecordFieldViewModel field = null!;
        field = new RecordFieldViewModel(RecordLabels.Field(kind), text =>
        {
            if (text is null)
            {
                return ChangeAsync(field, (r, p, _, w) => ManualEdits.SetField(r, p, kind, null, w));
            }
            var value = NumberText.Read(text, kind);
            return ChangeAsync(field, (r, p, _, w) => ManualEdits.SetField(r, p, kind, value, w));
        });
        _numbers.Add((kind, field));
        return field;
    }

    private RecordFieldViewModel Text(string label, Func<string?, ManualChange> change)
    {
        RecordFieldViewModel field = null!;
        return field = new(label, text => ChangeAsync(field, change(text)));
    }

    private StatRangeViewModel StatRange(NpcStat stat)
    {
        StatRangeViewModel row = null!;
        return row = new(stat, range => ChangeAsync(row, (r, p, _, w) => ManualEdits.SetStatRange(r, p, stat, range, w)));
    }

    private RecordFlagViewModel Flag(RecordFlagKind flag)
    {
        RecordFlagViewModel item = null!;
        return item = new(flag, RecordLabels.Flag(flag), on => ChangeAsync(item, (r, p, m, w) => ManualEdits.SetRecordFlag(r, p, flag, on, m, w)));
    }

    private RecordLinkViewModel Link(RecordLink link)
    {
        RecordLinkViewModel item = null!;
        return item = new(link, RecordLabels.Link(link), form => ChangeAsync(item, (r, p, _, w) => ManualEdits.SetLink(r, p, link, form, w)));
    }

    // the item changed is flagged with the records it was left out on
    private async Task<bool> ChangeAsync(ISkippable item, ManualChange change)
    {
        var step = await _change(change).ConfigureAwait(true);
        (Message, item.Skipped) = SkippedText.Of(step, _name);
        return step.Actions.Count > 0;
    }

    private Task<bool> SetAttachSlotAsync(ChipChange<FormKey> change) =>
        ChangeAsync(AttachSlots, (r, p, m, w) => ManualEdits.SetAttachParentSlot(r, p, change.Slot, change.Held, m, w));

    private Task<bool> ChangePropertyAsync(ObjectModPropertyChange change) =>
        ChangeAsync(Properties, (r, p, m, w) => ManualEdits.ChangeObjectModProperty(r, p, change.Old, change.New, m, w));

    private Task<bool> SetSlotAsync(ChipChange<int> change) => ChangeAsync(Slots, (r, p, m, w) => ManualEdits.SetSlot(r, p, change.Slot, change.Held, m, w));

    private static string SlotLabel(SlotHolding slot) => $"{slot.Slot.ToString(CultureInfo.CurrentCulture)} {SlotNames.Of(slot.Game, slot.Slot)}";

    private static string? Only(IReadOnlySet<string?> values) => values.Count == 1 ? values.Single() : null;
}
