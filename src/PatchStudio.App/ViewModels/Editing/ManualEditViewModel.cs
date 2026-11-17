// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Editing;

/// <summary>Direct changes to the selected records: a name, name tags and fields.</summary>
internal sealed class ManualEditViewModel : ReactiveObject
{
    /// <param name="apply">Applies the changes to the selection; returns how many Edits were skipped.</param>
    /// <param name="clear">Takes back the selection's manual Edits.</param>
    public ManualEditViewModel(Func<EditRequest, Task<int>> apply, Func<Task> clear)
    {
        var selected = this.WhenAnyValue(e => e.HasSelection);
        Apply = ReactiveCommand.CreateFromTask(async () =>
        {
            if (Request() is not { } request)
            {
                return;
            }
            var skipped = await apply(request).ConfigureAwait(true);
            Message = skipped > 0 ? Formats.Format(Formats.EditSkipped, skipped) : null;
            (Name, Prefix, Suffix, Weight, Value, ArmorRating, Damage) = ("", "", "", "", "", "", "");
        }, selected);
        Clear = ReactiveCommand.CreateFromTask(clear, selected);
        Observable.Merge(Apply.ThrownExceptions, Clear.ThrownExceptions).Subscribe(e => Message = e.Message);
    }

    public bool HasSelection
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Prefix
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Suffix
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Weight
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Value
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string ArmorRating
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Damage
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Why the last change was not, or not wholly, made.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Apply { get; }

    public ReactiveCommand<Unit, Unit> Clear { get; }

    private EditRequest? Request()
    {
        var fields = new Dictionary<RecordField, double>();
        foreach (var (field, label, text) in new[]
        {
            (RecordField.Weight, Strings.EditWeight, Weight),
            (RecordField.Value, Strings.EditValue, Value),
            (RecordField.ArmorRating, Strings.EditArmorRating, ArmorRating),
            (RecordField.Damage, Strings.EditDamage, Damage),
        })
        {
            if (text.Trim().Length == 0)
            {
                continue;
            }
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var number))
            {
                Message = Formats.Format(Formats.EditInvalidNumber, label);
                return null;
            }
            fields[field] = number;
        }
        return new EditRequest(Name.Trim(), Prefix.Trim(), Suffix.Trim(), fields);
    }
}
