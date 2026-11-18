// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Export;

/// <summary>Writes the project's Edits as a plugin or as patcher config files.</summary>
internal sealed class ExportViewModel : ReactiveObject
{
    private readonly ProjectSession _session;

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
        var format = this.WhenAnyValue(e => e.Format).DistinctUntilChanged();
        this.WhenAnyValue(e => e.ToPatcherConfig).Where(config => !config).Subscribe(_ => Zip = false);
        Choose = ReactiveCommand.Create<(EditType Type, string? Writer)>(choice => choose(choice.Type, choice.Writer));
        var plans = format.CombineLatest(Choose.StartWith(Unit.Default), (f, _) => f)
            .Select(f => Observable.FromAsync(() => Task.Run(() => Summarize(session, f)))
                .Catch((Exception e) => Observable.Return(new PlanSummary([e.Message], false, []))));
        Observable.Switch(plans)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(p =>
            {
                Plan = p;
                Choices = [.. p.Choices.Select(c => new FormatChoiceViewModel(c, (type, writer) => Choose.Execute((type, writer)).Subscribe()))];
            });
        // the name decides which files the export writes, and so where its rules fall among the installed ones
        var checks = format.CombineLatest(Choose.StartWith(Unit.Default), this.WhenAnyValue(e => e.Name).Throttle(TimeSpan.FromMilliseconds(250)), (f, _, n) => (Format: f, Name: n))
            .Select(c => Observable.FromAsync(() => Task.Run(() => Check(session, c.Format, c.Name)))
                .Catch((Exception e) => Observable.Return(new ConflictCheck([], Formats.Format(Formats.ExportConflictsFailed, e.Message)))));
        Observable.Switch(checks)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(c => Conflicts = c);
        ShowConflictList = ReactiveCommand.CreateFromTask(() => ShowConflicts.Handle(Conflicts.Lines));
        this.WhenAnyValue(e => e.Folder, e => e.Zip, ModFolderWarning).Subscribe(w => Warning = w);
        var ready = this.WhenAnyValue(e => e.Folder, e => e.Name, e => e.Plan, e => e.Warning, (f, n, p, w) => f.Length > 0 && n.Length > 0 && p.CanWrite && w is null);
        Export = ReactiveCommand.CreateFromTask(ExportAsync, ready);
        Preview = ReactiveCommand.CreateFromTask(PreviewAsync, ready);
        Preview.ThrownExceptions.Subscribe(e => (Output, Result) = ([], Formats.Format(Formats.ExportFailed, e.Message)));
        Export.ThrownExceptions.Subscribe(e => (Result, Problems) = (Formats.Format(Formats.ExportFailed, e.Message), []));
        Choose.ThrownExceptions.Subscribe(e => Result = Formats.Format(Formats.ExportFailed, e.Message));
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

    /// <summary>Writes one <c>.zip</c> instead of loose files; patcher config only.</summary>
    public bool Zip
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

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
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = new([], false, []);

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

    public string? ConflictSummary => Conflicts.Failure ?? (HasConflicts ? Formats.Format(Formats.ExportConflictCount, Conflicts.Lines.Count) : null);

    public bool HasConflicts => Conflicts.Lines.Count > 0;

    public ReactiveCommand<Unit, Unit> ShowConflictList { get; }

    /// <summary>Asks the view to list the conflicts.</summary>
    public Interaction<IReadOnlyList<string>, Unit> ShowConflicts { get; } = new();

    /// <summary>Asks the view for a folder, starting at the one given.</summary>
    public Interaction<string, string?> PickFolder { get; } = new();

    public ReactiveCommand<Unit, Unit> Export { get; }

    /// <summary>Writes into a temporary folder and shows what was written.</summary>
    public ReactiveCommand<Unit, Unit> Preview { get; }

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

    // a mod manager reads a mod's files from its folder, not from an archive inside it
    private string? ModFolderWarning(string folder, bool zip)
    {
        if (ModsDirectory is null || folder.Trim().Length == 0)
        {
            return null;
        }
        var target = Path.GetFullPath(Path.TrimEndingDirectorySeparator(folder));
        var mods = Path.GetFullPath(Path.TrimEndingDirectorySeparator(ModsDirectory));
        if (string.Equals(target, mods, StringComparison.Ordinal))
        {
            return Strings.ExportModsRoot;
        }
        return zip && string.Equals(Path.GetDirectoryName(target), mods, StringComparison.Ordinal) ? Strings.ExportModFolderZip : null;
    }

    private static PlanSummary Summarize(ProjectSession session, ExportFormat format)
    {
        var plan = session.Plan(format);
        if (plan.Assignments.Count == 0 && plan.Unexpressed.Count == 0 && plan.NotExported.Count == 0)
        {
            return new PlanSummary([Strings.ExportNothing], false, []);
        }
        string[] lines =
        [
            .. plan.Assignments.Select(a => Formats.Format(Formats.ExportPlanWriter, a.Writer.Info.DisplayName, a.Edits.Count)),
            .. plan.NotExported.Count > 0 ? [Formats.Format(Formats.ExportNotExportedCount, plan.NotExported.Count)] : Array.Empty<string>(),
            .. plan.Unexpressed.Count > 0 ? [Formats.Format(Formats.ExportUnexpressed, plan.Unexpressed.Count)] : Array.Empty<string>(),
        ];
        return new PlanSummary(lines, plan.Assignments.Count > 0, plan.Choices);
    }

    private async Task PreviewAsync()
    {
        var (format, name) = (Format, Name);
        var (files, result) = await Task.Run(() => ExportPreview.Of(_session, format, name)).ConfigureAwait(true);
        Output = files;
        SelectedOutput = files.Count > 0 ? files[0] : null;
        Problems = result.Problems;
    }

    private static ConflictCheck Check(ProjectSession session, ExportFormat format, string name) =>
        name.Trim().Length == 0
            ? new ConflictCheck([], null)
            : new ConflictCheck([.. session.RuntimeConflicts(format, name).Select(c => c.UndoneBy is { } framework
                ? Formats.Format(Formats.ExportConflictUndone, c.RecordName, c.Change, framework)
                : Formats.Format(Formats.ExportConflictUnapplied, c.RecordName, c.Change))], null);

    private async Task ExportAsync()
    {
        var (format, folder, name, zip) = (Format, Folder, Name, Zip);
        var result = await Task.Run(() => ExportRun.Write(_session, format, folder, name, zip)).ConfigureAwait(true);
        Result = Formats.Format(Formats.ExportDone, string.Join(", ", result.Files.Select(f => Path.Combine(folder, f))));
        Problems = result.Problems;
    }
}

/// <param name="Lines">One per writer, then the Edits not exported or left out.</param>
/// <param name="CanWrite">Some writer has Edits.</param>
/// <param name="Choices">The kinds of Edit some format can write.</param>
internal sealed record PlanSummary(IReadOnlyList<string> Lines, bool CanWrite, IReadOnlyList<FormatChoice> Choices);

/// <param name="Lines">One per change that does not last in game.</param>
/// <param name="Failure">Why the check could not run; null when it ran.</param>
internal sealed record ConflictCheck(IReadOnlyList<string> Lines, string? Failure);
