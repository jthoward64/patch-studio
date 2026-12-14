// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Export;

/// <summary>Writes the project's Edits as a plugin or as patcher config files.</summary>
internal sealed class ExportViewModel : ReactiveObject
{
    private readonly ProjectSession _session;
    private bool _planning;
    private bool _checking;
    private bool _previewing;
    private bool _running;

    /// <param name="session">The project.</param>
    /// <param name="choose">Records in the project the writer ID chosen for a kind of Edit, null for none.</param>
    /// <param name="folder">Suggested output folder.</param>
    /// <param name="name">Suggested base name for the plugin.</param>
    public ExportViewModel(ProjectSession session, Action<EditType, string?> choose, string folder, string name)
    {
        _session = session;
        Folder = folder;
        Name = name;
        ModsDirectory = session.Records.Data.Source.ModsDirectory;
        var takenIn = session.TakenIn;
        SwitchOff = HasTakenIn = takenIn.Count > 0;
        List<string> mods = [.. takenIn.Select(f => session.Modlist.ModOf(f) ?? f).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
        SwitchOffMods = Punctuation.List(mods);
        SwitchOffHint = Formats.Format(
            Formats.ExportSwitchOffHint, takenIn.Count,
            mods.Count > ModsNamed ? Formats.Format(Formats.EditSkippedMore, Punctuation.List(mods.Take(ModsNamed)), mods.Count - ModsNamed) : SwitchOffMods);
        var format = this.WhenAnyValue(e => e.Format).DistinctUntilChanged();
        this.WhenAnyValue(e => e.ToPatcherConfig).Where(config => !config).Subscribe(_ => Zip = false);
        Choose = ReactiveCommand.Create<(EditType Type, string? Writer)>(choice => choose(choice.Type, choice.Writer));
        // each request says it is pending, then gives its result
        var plans = format.CombineLatest(Choose.StartWith(Unit.Default), (f, _) => f)
            .Select(f => Observable.FromAsync(() => Task.Run(() => Summarize(session, f)))
                .Catch((Exception e) => Observable.Return(new PlanSummary([ProblemText.Of(e)], false, [])))
                .Select(p => (PlanSummary?)p)
                .StartWith((PlanSummary?)null));
        Observable.Switch(plans)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(p =>
            {
                SetWorking(ref _planning, p is null);
                if (p is not null)
                {
                    Plan = p;
                    Choices = [.. p.Choices.Select(c => new FormatChoiceViewModel(c, (type, writer) => Choose.Run((type, writer))))];
                }
            });
        var names = this.WhenAnyValue(e => e.Name).Throttle(TimeSpan.FromMilliseconds(250))
            .CombineLatest(this.WhenAnyValue(e => e.LoadLast), (n, last) => (Name: n, Last: last));
        // the names decide which files the export writes, and so where its rules fall among the installed ones
        var layouts = this.WhenAnyValue(e => e.Layout);
        var checks = format.CombineLatest(Choose.StartWith(Unit.Default), names, layouts, (f, _, n, l) => (Format: f, n.Name, n.Last, Layout: l))
            .Select(c => Observable.FromAsync(() => Task.Run(() => Check(session, c.Format, c.Name, c.Last, c.Layout)))
                .Catch((Exception e) => Observable.Return(new ConflictCheck([], Formats.Format(Formats.ExportConflictsFailed, ProblemText.Of(e)))))
                .Select(c => (ConflictCheck?)c)
                .StartWith((ConflictCheck?)null));
        Observable.Switch(checks)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(c =>
            {
                SetWorking(ref _checking, c is null);
                if (c is not null)
                {
                    Conflicts = c;
                }
            });
        var previews = this.WhenAnyValue(e => e.ShowPreview, e => e.SwitchOff, (show, off) => (Show: show, Off: off))
            .CombineLatest(format, Choose.StartWith(Unit.Default), names, layouts, (s, f, _, n, l) => (s.Show, s.Off, Format: f, n.Name, n.Last, Layout: l))
            .Select(p => p.Show
                ? Observable.FromAsync(() => Task.Run(() => PreviewOf(session, p.Format, p.Name, p.Off, p.Last, p.Layout)))
                    .Catch((Exception e) => Observable.Return(new PreviewResult([], [], Formats.Format(Formats.ExportFailed, ProblemText.Of(e)))))
                    .Select(r => (PreviewResult?)r)
                    .StartWith((PreviewResult?)null)
                : Observable.Return((PreviewResult?)PreviewResult.None));
        Observable.Switch(previews)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r =>
            {
                SetWorking(ref _previewing, r is null);
                if (r is not null)
                {
                    Show(r);
                }
            });
        ShowConflictList = ReactiveCommand.CreateFromTask(() => ShowConflicts.Handle(ConflictGroup.Of(Conflicts.Found, Conflicts.Names ?? (form => form.ToString()))));
        this.WhenAnyValue(e => e.Folder, e => e.Zip, ModFolderWarning).Subscribe(w => Warning = w);
        var ready = this.WhenAnyValue(
            e => e.Folder, e => e.Name, e => e.Plan, e => e.Warning, e => e.AskSpread, e => e.SpreadNew,
            (f, n, p, w, ask, spread) => f.Length > 0 && n.Length > 0 && p.CanWrite && w is null && !(ask && spread is null));
        Export = ReactiveCommand.CreateFromTask(ExportAsync, ready);
        Export.IsExecuting.Subscribe(r => SetWorking(ref _running, r));
        Export.ThrownExceptions.Subscribe(e => (Result, Problems) = (Formats.Format(Formats.ExportFailed, ProblemText.Of(e)), []));
        Choose.ThrownExceptions.Subscribe(e => Result = Formats.Format(Formats.ExportFailed, ProblemText.Of(e)));
        Browse = ReactiveCommand.CreateFromTask(async () =>
        {
            if (await PickFolder.Handle(Folder).ConfigureAwait(true) is { } picked)
            {
                Folder = picked;
            }
        });
        UseModFolder = ReactiveCommand.Create(
            () =>
            {
                (Folder, Zip) = (Path.Combine(ModsDirectory!, Name), false);
            },
            this.WhenAnyValue(e => e.Name, n => ModsDirectory is not null && n.Trim().Length > 0));
        this.WhenAnyValue(e => e.SelectedOutput).Subscribe(_ => this.RaisePropertyChanged(nameof(OutputText)));
        Close = ReactiveCommand.Create(() => { });
    }

    /// <summary>The mod manager's folder of mods; null when the modlist does not come from one.</summary>
    public string? ModsDirectory { get; }

    /// <summary>The plan, the conflict check, a preview or an export is still running.</summary>
    public bool Working => _planning || _checking || _previewing || _running;

    public bool HasModsDirectory => ModsDirectory is not null;

    /// <summary>Why the export cannot go where it is pointed.</summary>
    public string? Warning
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Points the export at a mod of the export's name in the mod manager's folder of mods.</summary>
    public ReactiveCommand<Unit, Unit> UseModFolder { get; }

    /// <summary>Writes patcher config files rather than a plugin.</summary>
    public bool ToPatcherConfig
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Format));
        }
    }

    /// <summary>Writes the plugin as Spriggit text.</summary>
    public bool AsSpriggit
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Format));
        }
    }

    public ExportFormat Format => ToPatcherConfig ? ExportFormat.PatcherConfig : AsSpriggit ? ExportFormat.Spriggit : ExportFormat.Plugin;

    /// <summary>The kinds of Edit some format can write, each with the one chosen or none.</summary>
    public IReadOnlyList<FormatChoiceViewModel> Choices
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasChoices));
        }
    } = [];

    public bool HasChoices => Choices.Count > 0;

    /// <summary>Records the format chosen for a kind of Edit.</summary>
    public ReactiveCommand<(EditType Type, string? Writer), Unit> Choose { get; }

    /// <summary>Whether the project took in installed rule files, which an export can switch off.</summary>
    public bool HasTakenIn { get; }

    /// <summary>Writes an empty copy of each rule file the project took in.</summary>
    public bool SwitchOff
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What switching them off writes, and which mods the export must win over.</summary>
    public string SwitchOffHint { get; }

    /// <summary>Every mod whose rule files the project took in.</summary>
    public string SwitchOffMods { get; }

    // more mods than this are counted in the hint rather than named
    private const int ModsNamed = 3;

    /// <summary>Writes one <c>.zip</c> instead of loose files; patcher config only.</summary>
    public bool Zip
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Starts config file names with <see cref="Exporter.LoadLastPrefix"/>; patcher config only.</summary>
    public bool LoadLast
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public static string LoadLastHint { get; } = Formats.Format(Formats.ExportLoadLastHint, Exporter.LoadLastPrefix);

    public string Folder
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Which writer gets how many Edits.</summary>
    public PlanSummary Plan
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(SplitText));
            this.RaisePropertyChanged(nameof(TooManyNewText));
            this.RaisePropertyChanged(nameof(AskSpread));
        }
    } = new([], false, []);

    /// <summary>Spreads a plugin export over as many plugins as its masters need.</summary>
    public bool SplitPlugins
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Layout));
        }
    } = true;

    /// <summary>Says how many plugins the export needs when one would have too many masters.</summary>
    public string? SplitText => Plan.Shape is { OverMasters: true } shape
        ? Formats.Format(Formats.ExportNeedsPlugins, shape.Plugins, shape.Masters, PluginLayout.MasterLimit)
        : null;

    /// <summary>Flags each plugin light that fits.</summary>
    public bool LightPlugins
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(TooManyNewText));
            this.RaisePropertyChanged(nameof(AskSpread));
            this.RaisePropertyChanged(nameof(Layout));
        }
    } = true;

    /// <summary>Says how many new records there are when one light plugin cannot hold them.</summary>
    public string? TooManyNewText => LightPlugins && Plan.Shape is { OverLight: true } shape
        ? Formats.Format(Formats.ExportTooManyNew, shape.NewRecords, shape.LightCapacity)
        : null;

    /// <summary>Whether to ask where new records too many for one light plugin go.</summary>
    public bool AskSpread => TooManyNewText is not null;

    /// <summary>Spreads new records over several light plugins, or keeps them in one full one; null until chosen.</summary>
    public bool? SpreadNew
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(SpreadChosen));
            this.RaisePropertyChanged(nameof(OneFullChosen));
            this.RaisePropertyChanged(nameof(Layout));
        }
    }

    public bool SpreadChosen
    {
        get => SpreadNew == true;
        set
        {
            if (value)
            {
                SpreadNew = true;
            }
        }
    }

    public bool OneFullChosen
    {
        get => SpreadNew == false;
        set
        {
            if (value)
            {
                SpreadNew = false;
            }
        }
    }

    /// <summary>How a plugin export lays its records out, as chosen.</summary>
    public PluginLayout Layout => new(SplitPlugins, LightPlugins, SpreadNew == true);

    public string? Result
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<string> Problems
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>What the export changes that runtime frameworks change back in game.</summary>
    public ConflictCheck Conflicts
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(ConflictSummary));
            this.RaisePropertyChanged(nameof(HasConflicts));
        }
    } = new([], null);

    public string? ConflictSummary => Conflicts.Failure ?? (HasConflicts ? Formats.Format(Formats.ExportConflictCount, Conflicts.Found.Count) : null);

    public bool HasConflicts => Conflicts.Found.Count > 0;

    public ReactiveCommand<Unit, Unit> ShowConflictList { get; }

    /// <summary>Asks the view to list the conflicts.</summary>
    public Interaction<IReadOnlyList<ConflictGroup>, Unit> ShowConflicts { get; } = new();

    /// <summary>Asks the view for a folder, starting at the one given.</summary>
    public Interaction<string, string?> PickFolder { get; } = new();

    public ReactiveCommand<Unit, Unit> Export { get; }

    /// <summary>Shows what the export would write, kept current as its options change.</summary>
    public bool ShowPreview
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the last preview wrote.</summary>
    public IReadOnlyList<OutputFile> Output
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasOutput));
        }
    } = [];

    public bool HasOutput => Output.Count > 0;

    public OutputFile? SelectedOutput
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The selected file's text, or what it is when it is not text.</summary>
    public string OutputText => SelectedOutput switch
    {
        null => "",
        { Text: { } text } => text,
        var file => Formats.Format(Formats.ExportPreviewBinary, file.Path, file.Size),
    };

    public ReactiveCommand<Unit, Unit> Browse { get; }

    public ReactiveCommand<Unit, Unit> Close { get; }

    private void SetWorking(ref bool part, bool value)
    {
        part = value;
        this.RaisePropertyChanged(nameof(Working));
    }

    // a mod manager reads a mod's files from its folder, not from an archive inside it; a folder of someone else's files is never written into
    private string? ModFolderWarning(string folder, bool zip)
    {
        if (folder.Trim().Length == 0)
        {
            return null;
        }
        var target = Path.GetFullPath(Path.TrimEndingDirectorySeparator(folder));
        var mods = ModsDirectory is null ? null : Path.GetFullPath(Path.TrimEndingDirectorySeparator(ModsDirectory));
        return string.Equals(target, mods, StringComparison.Ordinal) ? Strings.ExportModsRoot
            : zip && mods is not null && string.Equals(Path.GetDirectoryName(target), mods, StringComparison.Ordinal) ? Strings.ExportModFolderZip
            : !zip && ExportedMods.Foreign(target) ? Strings.ExportFolderForeign
            : null;
    }

    private static PlanSummary Summarize(ProjectSession session, ExportFormat format)
    {
        var plan = session.Plan(format);
        if (plan.Assignments.Count == 0 && plan.Rules.Count == 0 && plan.Unexpressed.Count == 0 && plan.NotExported.Count == 0)
        {
            return new PlanSummary([Strings.ExportNothing], false, []);
        }
        string[] lines =
        [
            .. plan.Assignments.Select(a => Formats.Format(Formats.ExportPlanWriter, WriterText.Name(a.Writer.Info), a.Edits.Count)),
            .. plan.Rules.GroupBy(r => r.Writer).Select(g => Formats.Format(Formats.ExportPlanRules, WriterText.Name(g.Key.Info), g.Count())),
            .. plan.Notes.Count > 0 ? [Formats.Format(Formats.ExportPlanNotes, plan.Notes.Count)] : Array.Empty<string>(),
            .. plan.NotExported.Count > 0 ? [Formats.Format(Formats.ExportNotExportedCount, plan.NotExported.Count)] : Array.Empty<string>(),
            .. plan.Unexpressed.Count > 0 ? [Formats.Format(Formats.ExportUnexpressed, plan.Unexpressed.Count)] : Array.Empty<string>(),
        ];
        var missing = plan.MissingMasters(session.Modlist);
        return new PlanSummary(lines, plan.Assignments.Count > 0 || plan.Rules.Count > 0, plan.Choices,
            missing.Count > 0 ? Formats.Format(Formats.ExportMissingMasters, Punctuation.List(missing.Select(m => m.FileName.String))) : null,
            session.PluginShape(format));
    }

    private static PreviewResult PreviewOf(ProjectSession session, ExportFormat format, string name, bool switchOff, bool loadLast, PluginLayout layout)
    {
        if (name.Trim().Length == 0)
        {
            return PreviewResult.None;
        }
        var (files, result) = ExportPreview.Of(session, format, name, switchOff, loadLast, layout);
        return new PreviewResult(files, Words(session, result.Problems), null);
    }

    // the file shown stays shown while the preview still writes it
    private void Show(PreviewResult preview)
    {
        var shown = SelectedOutput?.Path;
        Output = preview.Files;
        SelectedOutput = preview.Files.FirstOrDefault(f => string.Equals(f.Path, shown, StringComparison.Ordinal)) ?? (preview.Files.Count > 0 ? preview.Files[0] : null);
        Problems = preview.Problems;
        if (preview.Failure is not null)
        {
            Result = preview.Failure;
        }
    }

    private static ConflictCheck Check(ProjectSession session, ExportFormat format, string name, bool loadLast, PluginLayout layout)
    {
        if (name.Trim().Length == 0)
        {
            return new ConflictCheck([], null);
        }
        var found = session.RuntimeConflicts(format, name, loadLast, layout);
        return new ConflictCheck(found, null, FormNames.Of(session, ConflictText.Forms(found.Select(c => c.Change))));
    }

    private async Task ExportAsync()
    {
        var (format, folder, name, zip, switchOff, loadLast, layout) = (Format, Folder, Name, Zip, SwitchOff, LoadLast, Layout);
        var (result, problems) = await Task.Run(() =>
        {
            var result = ExportRun.Write(_session, format, folder, name, zip, switchOff, loadLast, layout);
            return (result, Words(_session, result.Problems));
        }).ConfigureAwait(true);
        Result = Formats.Format(Formats.ExportDone, result.Files.Count, folder);
        Problems = problems;
    }

    private static IReadOnlyList<string> Words(ProjectSession session, IReadOnlyList<Contract.Problem> problems)
    {
        var names = FormNames.Of(session, ProblemText.Forms(problems));
        return [.. problems.Select(p => ProblemText.Of(p, names))];
    }
}

/// <param name="Lines">One per writer, then the Edits not exported or left out.</param>
/// <param name="CanWrite">Some writer has Edits.</param>
/// <param name="Choices">The kinds of Edit some format can write.</param>
/// <param name="MissingMasters">Says which plugins the load order lacks the written plugin would need as masters; null when none.</param>
/// <param name="Shape">What a plugin export needs of its plugins; null for patcher config.</param>
internal sealed record PlanSummary(IReadOnlyList<string> Lines, bool CanWrite, IReadOnlyList<FormatChoice> Choices, string? MissingMasters = null, PluginShape? Shape = null);

/// <param name="Found">What does not last in game.</param>
/// <param name="Failure">Why the check could not run; null when it ran.</param>
/// <param name="Names">The names of the forms the conflicts name; null when there are none.</param>
internal sealed record ConflictCheck(IReadOnlyList<RuntimeConflict> Found, string? Failure, Func<FormKey, string>? Names = null);

/// <param name="Files">What the export would write.</param>
/// <param name="Problems">What it would not write, worded.</param>
/// <param name="Failure">Why the preview could not run; null when it ran.</param>
internal sealed record PreviewResult(IReadOnlyList<OutputFile> Files, IReadOnlyList<string> Problems, string? Failure)
{
    public static PreviewResult None { get; } = new([], [], null);
}
