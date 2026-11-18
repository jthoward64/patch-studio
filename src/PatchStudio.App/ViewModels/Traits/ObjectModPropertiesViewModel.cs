// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The properties the selected Fallout 4 object mods carry, and an editor to add one or replace one with another.</summary>
internal sealed class ObjectModPropertiesViewModel : ReactiveObject, IDisposable
{
    private readonly Subject<Exception> _errors = new();
    private readonly System.Reactive.Disposables.CompositeDisposable _subscriptions;
    private IReadOnlyDictionary<FormKey, string> _formLabels = new Dictionary<FormKey, string>();
    // a row loaded into the editor keeps its own type and form kind rather than the name's usual ones
    private bool _loading;

    /// <param name="change">Takes a property off the selected mods, gives them one, or both.</param>
    /// <param name="use">How the load order's mods of the selection's type use a property name.</param>
    /// <param name="forms">The records of a type.</param>
    public ObjectModPropertiesViewModel(
        Func<ObjectModPropertyChange, Task> change, Func<string, Task<ObjectModPropertyUse>> use, Func<RecordKind, Task<IReadOnlyList<RecordSummary>>> forms)
    {
        Types = [.. Enum.GetValues<ObjectModValueType>().Select(t => new ObjectModValueTypeChoice(t, TypeLabel(t)))];
        Change = ReactiveCommand.CreateFromTask(change);
        var draft = this.WhenAnyValue(p => p.Name, p => p.Type, p => p.Function, p => p.ValueText, p => p.Value2Text, p => p.IsOn, p => p.Form, (_, _, _, _, _, _, _) => Draft());
        Add = ReactiveCommand.CreateFromTask(() => change(new ObjectModPropertyChange(null, Draft()!)), draft.Select(d => d is not null));
        Replace = ReactiveCommand.CreateFromTask(
            () => change(new ObjectModPropertyChange(Editing!.Property, Draft()!)),
            this.WhenAnyValue(p => p.Editing).CombineLatest(draft, (editing, d) => editing is not null && d is not null));
        Edit = ReactiveCommand.Create<ObjectModPropertyRowViewModel>(Load);
        StopEditing = ReactiveCommand.Create(() => { Editing = null; });
        _subscriptions = new System.Reactive.Disposables.CompositeDisposable(
            Observable.Switch(this.WhenAnyValue(p => p.Name).Where(n => n is not null && !_loading)
                .Select(n => Observable.FromAsync(() => use(n!)).Catch((Exception e) => Fail(e, ObjectModPropertyUse.None))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(Default),
            Observable.Switch(this.WhenAnyValue(p => p.FormKind).Select(k => k is null
                    ? Observable.Return<IReadOnlyList<RecordSummary>>([])
                    : Observable.FromAsync(() => forms(k.Kind)).Catch((Exception e) => Fail<IReadOnlyList<RecordSummary>>(e, []))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(ShowForms));
    }

    /// <summary>Why a lookup failed.</summary>
    public IObservable<Exception> Errors => _errors;

    public ReactiveCommand<ObjectModPropertyChange, Unit> Change { get; }

    public ReactiveCommand<Unit, Unit> Add { get; }

    /// <summary>Replaces the row being edited with the editor's property.</summary>
    public ReactiveCommand<Unit, Unit> Replace { get; }

    /// <summary>Loads a row into the editor, to replace it.</summary>
    public ReactiveCommand<ObjectModPropertyRowViewModel, Unit> Edit { get; }

    public ReactiveCommand<Unit, Unit> StopEditing { get; }

    /// <summary>Whether any selected record is an object mod.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Updated in place, keeping rows that still match.</summary>
    public ObservableCollection<ObjectModPropertyRowViewModel> Rows { get; } = [];

    /// <summary>The row the editor replaces; null when it adds.</summary>
    public ObjectModPropertyRowViewModel? Editing
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(EditingLabel));
        }
    }

    /// <summary>Which row the editor replaces; null when it adds.</summary>
    public string? EditingLabel => Editing is { } row ? Formats.Format(Formats.EditPropertyEditing, $"{row.Name} {row.Function} {row.Value}") : null;

    /// <summary>The property names the selected mods take.</summary>
    public IReadOnlyList<string> Names
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public string? Name
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            ShowFunctions();
        }
    }

    public IReadOnlyList<ObjectModValueTypeChoice> Types { get; }

    public ObjectModValueTypeChoice? Type
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            ShowFunctions();
            this.RaisePropertyChanged(nameof(TakesNumber));
            this.RaisePropertyChanged(nameof(TakesOn));
            this.RaisePropertyChanged(nameof(TakesForm));
        }
    }

    /// <summary>The functions the type and name take.</summary>
    public IReadOnlyList<ObjectModFunctionChoice> Functions
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public ObjectModFunctionChoice? Function
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(TakesSecondNumber));
        }
    }

    public bool TakesNumber => Type?.Type is not (null or ObjectModValueType.Bool or ObjectModValueType.FormInt);

    /// <summary>Whether a multiply and add takes the number added.</summary>
    public bool TakesSecondNumber => Function?.Function == ObjectModFunction.MultAndAdd;

    public bool TakesOn => Type?.Type == ObjectModValueType.Bool;

    public bool TakesForm => Type?.Type is ObjectModValueType.FormInt or ObjectModValueType.FormFloat;

    public string? ValueText
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Value2Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The record types a form can be.</summary>
    public IReadOnlyList<FormKindChoice> FormKinds
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public FormKindChoice? FormKind
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The form kind's records, after none.</summary>
    public IReadOnlyList<LinkChoice> FormChoices
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public LinkChoice? Form
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="state">What the selected records hold.</param>
    /// <param name="formLabels">The labels of the forms their properties name.</param>
    /// <param name="formKinds">The record types a form can be.</param>
    public void Show(ManualState state, IReadOnlyDictionary<FormKey, string> formLabels, IReadOnlyList<RecordKind> formKinds)
    {
        Applies = state.ObjectModRecords > 0;
        _formLabels = formLabels;
        if (!Names.SequenceEqual(state.ObjectModPropertyNames))
        {
            Names = state.ObjectModPropertyNames;
        }
        if (!FormKinds.Select(k => k.Kind).SequenceEqual(formKinds))
        {
            FormKinds = [.. formKinds.Select(k => new FormKindChoice(k))];
            FormKind = FormKinds.FirstOrDefault(k => k.Kind == FormKind?.Kind);
        }
        CollectionSync.To(Rows, [.. state.ObjectModProperties
            .OrderBy(p => p.Key.Name, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Key.Function).ThenBy(p => p.Key.Value)
            .Select(p => Rows.FirstOrDefault(r => r.Property == p.Key && r.IsPartial == (p.Value < state.ObjectModRecords))
                ?? new ObjectModPropertyRowViewModel(p.Key, FunctionLabel(p.Key.Function), ValueLabel(p.Key), p.Value < state.ObjectModRecords))]);
        if (Editing is { } editing && !state.ObjectModProperties.ContainsKey(editing.Property))
        {
            Editing = null;
        }
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _errors.Dispose();
    }

    private void Load(ObjectModPropertyRowViewModel row)
    {
        var property = row.Property;
        _loading = true;
        try
        {
            Name = property.Name;
        }
        finally
        {
            _loading = false;
        }
        Type = Types.Single(t => t.Type == property.Type);
        Function = Functions.FirstOrDefault(f => f.Function == property.Function);
        ValueText = Number(property.Value);
        Value2Text = Number(property.Value2);
        IsOn = property.Value != 0;
        Form = property.Form is { } form ? new LinkChoice(form, _formLabels.GetValueOrDefault(form) ?? form.ToString()) : null;
        Editing = row;
    }

    // the name's usual kind of value and form type
    private void Default(ObjectModPropertyUse use)
    {
        if (use.Types.Count > 0)
        {
            Type = Types.Single(t => t.Type == use.Types[0]);
        }
        else
        {
            Type ??= Types.Single(t => t.Type == ObjectModValueType.Number);
        }
        if (FormKinds.FirstOrDefault(k => use.FormKinds.Count > 0 && k.Kind == use.FormKinds[0]) is { } kind)
        {
            FormKind = kind;
        }
    }

    private void ShowFunctions()
    {
        Functions = Type is null
            ? []
            : [.. ObjectModPropertyIds.Functions(Type.Type)
                .Where(f => !(Name == "Keywords" && Type.Type == ObjectModValueType.FormInt && f == ObjectModFunction.Add))
                .Select(f => new ObjectModFunctionChoice(f, FunctionLabel(f)))];
        Function = Functions.FirstOrDefault(f => f.Function == Function?.Function) ?? (Functions.Count > 0 ? Functions[0] : null);
    }

    // a form not of the kind shown stays picked
    private void ShowForms(IReadOnlyList<RecordSummary> records)
    {
        List<LinkChoice> choices = [new LinkChoice(null, Strings.EditLinkNone), .. records.Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r)))];
        var picked = Form?.Form is { } form ? choices.FirstOrDefault(c => c.Form == form) ?? Form : null;
        if (picked is not null && !choices.Contains(picked))
        {
            choices.Insert(1, picked);
        }
        FormChoices = choices;
        Form = picked ?? choices[0];
    }

    private ObjectModProperty? Draft()
    {
        if (Name is not { } name || Type?.Type is not { } type || Function?.Function is not { } function)
        {
            return null;
        }
        var whole = type is ObjectModValueType.WholeNumber or ObjectModValueType.Enum;
        double value = 0;
        if (type == ObjectModValueType.Bool)
        {
            value = IsOn ? 1 : 0;
        }
        else if (TakesNumber)
        {
            if (Parse(ValueText, whole) is not { } parsed)
            {
                return null;
            }
            value = parsed;
        }
        double value2 = 0;
        if (TakesSecondNumber && !string.IsNullOrWhiteSpace(Value2Text))
        {
            if (Parse(Value2Text, whole) is not { } second)
            {
                return null;
            }
            value2 = second;
        }
        return new ObjectModProperty(name, type, function, value, value2, TakesForm ? Form?.Form : null);
    }

    private static double? Parse(string? text, bool whole) =>
        whole
            ? long.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var integer) ? integer : null
            : double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var number) ? number : null;

    private IObservable<T> Fail<T>(Exception error, T fallback)
    {
        _errors.OnNext(error);
        return Observable.Return(fallback);
    }

    private string ValueLabel(ObjectModProperty property)
    {
        string Form() => property.Form is { } form ? _formLabels.GetValueOrDefault(form) ?? form.ToString() : Strings.EditLinkNone;
        return property switch
        {
            { Type: ObjectModValueType.Bool } => property.Value != 0 ? Strings.EditPropertyTrue : Strings.EditPropertyFalse,
            { Type: ObjectModValueType.FormInt } => Form(),
            { Type: ObjectModValueType.FormFloat } => Formats.Format(Formats.EditPropertyFormValue, Form(), Number(property.Value)),
            { Function: ObjectModFunction.MultAndAdd } => Formats.Format(Formats.EditPropertyMultAndAddValue, Number(property.Value), Number(property.Value2)),
            _ => Number(property.Value),
        };
    }

    // plugins store floats, so seven digits leave out their rounding noise
    private static string Number(double value) => value.ToString("G7", CultureInfo.CurrentCulture);

    private static string TypeLabel(ObjectModValueType type) => type switch
    {
        ObjectModValueType.WholeNumber => Strings.EditPropertyTypeWholeNumber,
        ObjectModValueType.Bool => Strings.EditPropertyTypeBool,
        ObjectModValueType.Enum => Strings.EditPropertyTypeEnum,
        ObjectModValueType.FormInt => Strings.EditPropertyTypeForm,
        ObjectModValueType.FormFloat => Strings.EditPropertyTypeFormNumber,
        _ => Strings.EditPropertyTypeNumber,
    };

    private static string FunctionLabel(ObjectModFunction function) => function switch
    {
        ObjectModFunction.Add => Strings.EditPropertyAdd,
        ObjectModFunction.MultAndAdd => Strings.EditPropertyMultAndAdd,
        ObjectModFunction.Remove => Strings.EditPropertyRemove,
        ObjectModFunction.And => Strings.EditPropertyAnd,
        ObjectModFunction.Or => Strings.EditPropertyOr,
        _ => Strings.EditPropertySet,
    };
}
