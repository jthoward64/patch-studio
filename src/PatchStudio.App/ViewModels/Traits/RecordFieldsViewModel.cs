// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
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
    private readonly List<(RecordField Kind, RecordFieldViewModel Field)> _numbers = [];

    /// <param name="change">Makes a change to the selection as one undo step; returns it, with how many Edits no writer could express.</param>
    /// <param name="clear">Takes back the selection's manual Edits.</param>
    /// <param name="propertyUse">How the load order's object mods of the selection's type use a property name.</param>
    /// <param name="records">The records of a type.</param>
    public RecordFieldsViewModel(
        Func<ManualChange, Task<ManualEditStep>> change, Func<Task> clear, Func<string, Task<ObjectModPropertyUse>> propertyUse, Func<RecordKind, Task<IReadOnlyList<RecordSummary>>> records)
    {
        _change = change;
        Name = new(Strings.EditName, text => ChangeAsync((r, p, w) => ManualEdits.SetName(r, p, text, w)));
        Prefix = new(Strings.EditPrefix, text => ChangeAsync((r, p, w) => ManualEdits.SetTag(r, p, NameTagPosition.Prefix, text, w)));
        Suffix = new(Strings.EditSuffix, text => ChangeAsync((r, p, w) => ManualEdits.SetTag(r, p, NameTagPosition.Suffix, text, w)));
        Numbers =
        [
            Number(RecordField.Weight, Strings.EditWeight),
            Number(RecordField.Value, Strings.EditValue),
            Number(RecordField.ArmorRating, Strings.EditArmorRating),
            Number(RecordField.Damage, Strings.EditDamage),
            Number(RecordField.CritDamage, Strings.EditCritDamage),
            Number(RecordField.Speed, Strings.EditSpeed),
            Number(RecordField.Reach, Strings.EditReach),
            Number(RecordField.Stagger, Strings.EditStagger),
            Number(RecordField.RangeMin, Strings.EditRangeMin),
            Number(RecordField.RangeMax, Strings.EditRangeMax),
            Number(RecordField.ActionPointCost, Strings.EditActionPointCost),
            Number(RecordField.CritChanceMult, Strings.EditCritChanceMult),
            Number(RecordField.CritDamageMult, Strings.EditCritDamageMult),
            Number(RecordField.BashDamage, Strings.EditBashDamage),
            Number(RecordField.WaterHeight, Strings.EditWaterHeight),
            Number(RecordField.GlobalValue, Strings.EditGlobalValue),
        ];
        Links =
        [
            Link(RecordLink.Location, Strings.EditLocation),
            Link(RecordLink.LightingTemplate, Strings.EditLightingTemplate),
            Link(RecordLink.ImageSpace, Strings.EditImageSpace),
            Link(RecordLink.Music, Strings.EditMusic),
            Link(RecordLink.AcousticSpace, Strings.EditAcousticSpace),
            Link(RecordLink.EncounterZone, Strings.EditEncounterZone),
            Link(RecordLink.SkyRegion, Strings.EditSkyRegion),
            Link(RecordLink.ParentLocation, Strings.EditParentLocation),
            Link(RecordLink.Ammo, Strings.EditAmmo),
            Link(RecordLink.AttachPoint, Strings.EditAttachPoint),
            Link(RecordLink.InstanceNamingRule, Strings.EditInstanceNamingRule),
            Link(RecordLink.WorkbenchKeyword, Strings.EditWorkbenchKeyword),
            Link(RecordLink.CreatedObject, Strings.EditCreatedObject),
            Link(RecordLink.NpcAmmoList, Strings.EditNpcAmmoList),
            Link(RecordLink.BaseObject, Strings.EditBaseObject),
        ];
        Flags =
        [
            Flag(RecordFlagKind.HasWater, Strings.FlagHasWater),
            Flag(RecordFlagKind.CantTravelFromHere, Strings.FlagCantTravelFromHere),
            Flag(RecordFlagKind.NoLodWater, Strings.FlagNoLodWater),
            Flag(RecordFlagKind.PublicArea, Strings.FlagPublicArea),
            Flag(RecordFlagKind.HandChanged, Strings.FlagHandChanged),
            Flag(RecordFlagKind.ShowSky, Strings.FlagShowSky),
            Flag(RecordFlagKind.UseSkyLighting, Strings.FlagUseSkyLighting),
            Flag(RecordFlagKind.HiddenFromInteriorCellList, Strings.FlagHiddenFromInteriorCellList),
            Flag(RecordFlagKind.SunlightShadows, Strings.FlagSunlightShadows),
            Flag(RecordFlagKind.DistantLodOnly, Strings.FlagDistantLodOnly),
            Flag(RecordFlagKind.PlayerFollowersCannotTravelHere, Strings.FlagPlayerFollowersCannotTravelHere),
            Flag(RecordFlagKind.InitiallyDisabled, Strings.FlagInitiallyDisabled),
        ];
        Slots = new RecordSlotsViewModel(SetSlotAsync);
        AttachSlots = new RecordAttachSlotsViewModel(SetAttachSlotAsync);
        Properties = new ObjectModPropertiesViewModel(ChangePropertyAsync, propertyUse, records);
        Clear = ReactiveCommand.CreateFromTask(clear, this.WhenAnyValue(f => f.HasManualEdits));
        Observable.Merge([Clear.ThrownExceptions, Slots.Change.ThrownExceptions, AttachSlots.Change.ThrownExceptions, Properties.Errors,
            Properties.Change.ThrownExceptions, Properties.Add.ThrownExceptions, Properties.Replace.ThrownExceptions, .. Links.Select(l => l.Set.ThrownExceptions), .. Flags.Select(f => f.Set.ThrownExceptions), .. new[] { Name, Prefix, Suffix }.Concat(Numbers).Select(f => f.Commit.ThrownExceptions)])
            .Subscribe(e => Message = e.Message);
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

    public RecordSlotsViewModel Slots { get; }

    /// <summary>The attach parent slots of Fallout 4 weapons, armor and object mods.</summary>
    public RecordAttachSlotsViewModel AttachSlots { get; }

    /// <summary>The properties of Fallout 4 object mods.</summary>
    public ObjectModPropertiesViewModel Properties { get; }

    /// <summary>Weight, value, armor rating, a weapon's damage and other stats, and a cell's water height.</summary>
    public IReadOnlyList<RecordFieldViewModel> Numbers { get; }

    /// <summary>Why the last change was not, or not wholly, made.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Clear { get; }

    /// <param name="state">What the selected records hold.</param>
    /// <param name="selected">Whether any are selected.</param>
    /// <param name="targets">The records each link the records have can hold.</param>
    /// <param name="attachPoints">The load order's attach point keywords.</param>
    public void Show(ManualState state, bool selected, IReadOnlyDictionary<RecordLink, IReadOnlyList<RecordSummary>> targets, IReadOnlyList<RecordSummary> attachPoints)
    {
        HasSelection = selected;
        HasManualEdits = state.HasManualEdits;
        Name.Show(state.Nameable, Only(state.Names), state.Names.Count > 1);
        Prefix.Show(state.Nameable, Only(state.Prefixes), state.Prefixes.Count > 1);
        Suffix.Show(state.Nameable, Only(state.Suffixes), state.Suffixes.Count > 1);
        foreach (var link in Links)
        {
            link.Show(state.Links.GetValueOrDefault(link.Link), targets.GetValueOrDefault(link.Link) ?? []);
        }
        foreach (var flag in Flags)
        {
            flag.Show(state.Flags.GetValueOrDefault(flag.Flag));
        }
        HasFlags = Flags.Any(f => f.Applies);
        Slots.Show(state);
        AttachSlots.Show(state, attachPoints);
        foreach (var (kind, field) in _numbers)
        {
            var values = state.Fields.GetValueOrDefault(kind);
            field.Show(values is not null, values is { Count: 1 } ? Format(values.Single()) : null, values is { Count: > 1 });
        }
    }

    /// <summary>Forgets why the last change was not made, once the selection moves on.</summary>
    public void ClearMessage() => Message = null;

    public void Dispose() => Properties.Dispose();

    private RecordFieldViewModel Number(RecordField kind, string label)
    {
        var field = new RecordFieldViewModel(label, text =>
        {
            if (text is null)
            {
                return ChangeAsync((r, p, w) => ManualEdits.SetField(r, p, kind, null, w));
            }
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value))
            {
                throw new FormatException(Formats.Format(Formats.EditInvalidNumber, label));
            }
            return ChangeAsync((r, p, w) => ManualEdits.SetField(r, p, kind, value, w));
        });
        _numbers.Add((kind, field));
        return field;
    }

    private RecordFlagViewModel Flag(RecordFlagKind flag, string label) =>
        new(flag, label, on => ChangeAsync((r, p, w) => ManualEdits.SetRecordFlag(r, p, flag, on, w)));

    private RecordLinkViewModel Link(RecordLink link, string label) =>
        new(link, label, form => ChangeAsync((r, p, w) => ManualEdits.SetLink(r, p, link, form, w)));

    private async Task<bool> ChangeAsync(ManualChange change)
    {
        var step = await _change(change).ConfigureAwait(true);
        Message = step.Skipped > 0 ? Formats.Format(Formats.EditSkipped, step.Skipped) : null;
        return step.Actions.Count > 0;
    }

    private Task<bool> SetAttachSlotAsync(AttachSlotChange change) => ChangeAsync((r, p, w) => ManualEdits.SetAttachParentSlot(r, p, change.Slot, change.Held, w));

    private Task<bool> ChangePropertyAsync(ObjectModPropertyChange change) =>
        ChangeAsync((r, p, w) => ManualEdits.ChangeObjectModProperty(r, p, change.Old, change.New, w));

    private Task<bool> SetSlotAsync(SlotChange change) => ChangeAsync((r, p, w) => ManualEdits.SetSlot(r, p, change.Slot, change.Held, w));

    private static string? Only(IReadOnlySet<string?> values) => values.Count == 1 ? values.Single() : null;

    // plugins store floats, so seven digits leave out their rounding noise
    private static string Format(double value) => value.ToString("G7", CultureInfo.CurrentCulture);
}
