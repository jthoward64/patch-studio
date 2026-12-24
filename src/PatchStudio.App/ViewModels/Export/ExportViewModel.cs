// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Export;

/// <summary>Writes each target the project's layers use to a file under its output name, starting from how the project was last exported.</summary>
internal sealed class ExportViewModel : ReactiveObject
{
    private readonly ProjectSession _session;
    private bool _planning;
    private bool _previewing;
    private bool _running;

    /// <param name="session">The project.</param>
    /// <param name="folder">Suggested output folder, before the project's first export.</param>
    /// <param name="name">Suggested name of the mod folder or archive, before the project's first export.</param>
    public ExportViewModel(ProjectSession session, string folder, string name)
    {
        _session = session;
        var last = session.Project.LastExport ?? new ExportSettings(folder, name, ExportFormat.Plugin, Zip: false, Split: true, Light: true, SpreadNew: null);
        (Folder, Name, AsSpriggit, Zip, SplitPlugins, LightPlugins, SpreadNew) =
            (last.Folder, last.Name, last.Format == ExportFormat.Spriggit, last.Zip, last.Split, last.Light, last.SpreadNew);
        ModsDirectory = session.Records.Data.Source.ModsDirectory;
        var format = this.WhenAnyValue(e => e.Format).DistinctUntilChanged();
        // the request says it is pending, then gives its result
        Observable.FromAsync(() => Task.Run(() => Summarize(session)))
            .Catch((Exception e) => Observable.Return(new PlanSummary([ProblemText.Of(e)], false)))
            .Select(p => (PlanSummary?)p)
            .StartWith((PlanSummary?)null)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(p =>
            {
                SetWorking(ref _planning, p is null);
                if (p is not null)
                {
                    Plan = p;
                }
            });
        var layouts = this.WhenAnyValue(e => e.Layout);
        var previews = this.WhenAnyValue(e => e.ShowPreview)
            .CombineLatest(format, layouts, (show, f, l) => (Show: show, Format: f, Layout: l))
            .Select(p => p.Show
                ? Observable.FromAsync(() => Task.Run(() => PreviewOf(session, p.Format, p.Layout)))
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
        this.WhenAnyValue(e => e.Folder, e => e.Zip, (f, zip) => (Folder: f, Zip: zip))
            .Latest((to, cancel) => Task.Run(() => Check(to.Folder, to.Zip), cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => Checked = a.Error is { } unreadable ? new FolderCheck(a.Request.Folder, a.Request.Zip, Formats.Format(Formats.ExportFolderUnreadable, ProblemText.Of(unreadable))) : a.Result);
        var ready = this.WhenAnyValue(
            e => e.Folder, e => e.Zip, e => e.Plan, e => e.Checked, e => e.AskSpread, e => e.SpreadNew,
            (f, zip, p, c, ask, spread) => (zip || f.Length > 0) && p.CanWrite && c is { Refusal: null } && c.Folder == f && c.Zip == zip && !(ask && spread is null));
        Export = ReactiveCommand.CreateFromTask(ExportAsync, ready);
        Export.IsExecuting.Subscribe(r => SetWorking(ref _running, r));
        Export.ThrownExceptions.Subscribe(e => (Incomplete, Result, Problems) = (true, Formats.Format(Formats.ExportFailed, ProblemText.Of(e)), []));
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
                (Folder, Zip) = (Path.Combine(ModsDirectory!, FileNames.Safe(Name)), false);
            },
            this.WhenAnyValue(e => e.Name, n => ModsDirectory is not null && n.Trim().Length > 0));
        this.WhenAnyValue(e => e.SelectedOutput).Subscribe(_ => this.RaisePropertyChanged(nameof(OutputText)));
        Close = ReactiveCommand.Create(() => { });
    }

    /// <summary>The mod manager's folder of mods; null when the modlist does not come from one.</summary>
    public string? ModsDirectory { get; }

    /// <summary>The plan, a preview or an export is still running.</summary>
    public bool Working => _planning || _previewing || _running;

    public bool HasModsDirectory => ModsDirectory is not null;

    /// <summary>Why the export cannot go where it is pointed.</summary>
    public string? Warning => Checked?.Refusal;

    /// <summary>What the export takes over where it is pointed.</summary>
    public string? Notice => Checked?.Notice;

    /// <summary>The last folder looked at, off the UI thread as it may be large or slow; null before the first.</summary>
    public FolderCheck? Checked
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Warning));
            this.RaisePropertyChanged(nameof(Notice));
        }
    }

    /// <summary>Points the export at a mod of the export's name in the mod manager's folder of mods.</summary>
    public ReactiveCommand<Unit, Unit> UseModFolder { get; }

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

    public ExportFormat Format => AsSpriggit ? ExportFormat.Spriggit : ExportFormat.Plugin;

    /// <summary>Writes one <c>.zip</c> instead of loose files.</summary>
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

    /// <summary>The name of the mod folder or archive.</summary>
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
    } = new([], false);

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

    /// <summary>Whether <see cref="Result"/> tells of an export that failed or left something out.</summary>
    public bool Incomplete
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<string> Problems
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Asks the view for a folder, starting at the one given.</summary>
    public Interaction<string, string?> PickFolder { get; } = new();

    /// <summary>Asks the view where to save the archive, suggesting the path given; null when the user cancels.</summary>
    public Interaction<string, string?> PickArchive { get; } = new();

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

    // a folder of someone else's files is never written into
    private FolderCheck Check(string folder, bool zip)
    {
        if (zip || folder.Trim().Length == 0)
        {
            return new FolderCheck(folder, zip);
        }
        var target = Path.GetFullPath(Path.TrimEndingDirectorySeparator(folder));
        var mods = ModsDirectory is null ? null : Path.GetFullPath(Path.TrimEndingDirectorySeparator(ModsDirectory));
        var refusal = string.Equals(target, mods, StringComparison.Ordinal) ? Strings.ExportModsRoot
            : ExportedMods.Foreign(target) ? Strings.ExportFolderForeign
            : null;
        var notice = ExportedMods.ProjectOf(target) is not { } project || project == _session.Project.Id ? null
            : new BuiltMod(target).Parts.Count > 0 ? Strings.ExportFolderOtherBuilt
            : Strings.ExportFolderOther;
        return new FolderCheck(folder, zip, refusal, notice);
    }

    private static PlanSummary Summarize(ProjectSession session)
    {
        var (plan, files) = (session.Plan(), session.HeldFiles());
        if (files == 0 && plan.Assignments.Count == 0 && plan.Rules.Count == 0 && plan.Unexpressed.Count == 0)
        {
            return new PlanSummary([Strings.ExportNothing], false);
        }
        string[] lines =
        [
            .. plan.Assignments.Select(a => Formats.Format(Formats.ExportPlanWriter, WriterText.Name(a.Writer.Info), a.Edits.Count)),
            .. plan.Rules.GroupBy(r => r.Writer).Select(g => Formats.Format(Formats.ExportPlanRules, WriterText.Name(g.Key.Info), g.Count())),
            .. files > 0 ? [Formats.Format(Formats.ExportPlanFiles, files)] : Array.Empty<string>(),
            .. plan.Notes.Count > 0 ? [Formats.Format(Formats.ExportPlanNotes, plan.Notes.Count)] : Array.Empty<string>(),
            .. plan.Unexpressed.Count > 0 ? [Formats.Format(Formats.ExportUnexpressed, plan.Unexpressed.Count)] : Array.Empty<string>(),
        ];
        var shape = session.PluginShape();
        return new PlanSummary(lines, files > 0 || plan.Assignments.Count > 0 || plan.Rules.Count > 0,
            shape is { Missing: { Count: > 0 } missing } ? Formats.Format(Formats.ExportMissingMasters, Punctuation.List(missing.Select(m => m.FileName.String))) : null,
            shape);
    }

    private static PreviewResult PreviewOf(ProjectSession session, ExportFormat format, PluginLayout layout)
    {
        var (files, result) = ExportPreview.Of(session, format, layout);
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
            (Incomplete, Result) = (true, preview.Failure);
        }
    }

    private async Task ExportAsync()
    {
        ExportTarget target = new ExportFolder(Folder);
        if (Zip)
        {
            if (await PickArchive.Handle(SuggestedArchive()).ConfigureAwait(true) is not { } archive)
            {
                return;
            }
            target = new ExportArchive(archive);
        }
        var (format, layout) = (Format, Layout);
        var settings = new ExportSettings(Folder, Name, format, Zip, SplitPlugins, LightPlugins, AskSpread ? SpreadNew : null);
        var (result, problems) = await Task.Run(() =>
        {
            var result = ExportRun.Write(_session, format, target, layout);
            if (result.Files.Count > 0)
            {
                _session.KeepExport(settings);
            }
            return (result, Words(_session, result.Problems));
        }).ConfigureAwait(true);
        (Incomplete, Result, Problems) = (!result.Complete, Said(target, result), problems);
        if (target is ExportFolder && Checked is { } check && check.Folder == settings.Folder)
        {
            // it is this project's now
            Checked = check with { Notice = null };
        }
    }

    private static string Said(ExportTarget target, ExportResult result) => (target, result.Complete) switch
    {
        (ExportArchive zip, true) => Formats.Format(Formats.ExportDoneArchive, zip.Archive),
        (ExportArchive zip, false) => Formats.Format(result.Files.Count > 0 ? Formats.ExportIncompleteArchive : Formats.ExportArchiveKept, zip.Archive),
        (ExportFolder folder, true) => Formats.Format(Formats.ExportDone, result.Files.Count, folder.Folder),
        (ExportFolder folder, false) => Formats.Format(Formats.ExportIncomplete, result.Files.Count, folder.Folder),
        _ => throw new ArgumentException($"No words for {target}", nameof(target)),
    };

    // beside the folder export, named for the project; no folder leaves where to the picker
    private string SuggestedArchive()
    {
        var file = FileNames.Safe(Name.Trim().Length > 0 ? Name : _session.Project.Name) + ".zip";
        return Folder.Trim().Length > 0 && Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder))) is { } beside
            ? Path.Combine(beside, file)
            : file;
    }

    private static IReadOnlyList<string> Words(ProjectSession session, IReadOnlyList<Contract.Problem> problems)
    {
        var names = FormNames.Of(session, ProblemText.Forms(problems));
        return [.. problems.Select(p => ProblemText.Of(p, names))];
    }
}

/// <param name="Lines">One per writer, then the layers' files and the Edits left out.</param>
/// <param name="CanWrite">Some writer has Edits, or a layer files.</param>
/// <param name="MissingMasters">Says which plugins the load order lacks the written plugin would need as masters; null when none.</param>
/// <param name="Shape">What the Plugin target needs of its plugins; null when it writes nothing.</param>
internal sealed record PlanSummary(IReadOnlyList<string> Lines, bool CanWrite, string? MissingMasters = null, PluginShape? Shape = null);

/// <param name="Folder">The folder looked at.</param>
/// <param name="Zip">Whether it was for a zip, which any folder will do for.</param>
/// <param name="Refusal">Why the export cannot go there; null when it can.</param>
/// <param name="Notice">What of another project's the export takes over there; null for nothing.</param>
internal sealed record FolderCheck(string Folder, bool Zip, string? Refusal = null, string? Notice = null);

/// <param name="Files">What the export would write.</param>
/// <param name="Problems">What it would not write, worded.</param>
/// <param name="Failure">Why the preview could not run; null when it ran.</param>
internal sealed record PreviewResult(IReadOnlyList<OutputFile> Files, IReadOnlyList<string> Problems, string? Failure)
{
    public static PreviewResult None { get; } = new([], [], null);
}
