// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Export;

/// <summary>Writes the project's Edits in the formats a preset chooses.</summary>
internal sealed class ExportViewModel : ReactiveObject
{
    private readonly ProjectSession _session;

    /// <param name="session">The project.</param>
    /// <param name="folder">Suggested output folder.</param>
    /// <param name="name">Suggested base name for the files.</param>
    public ExportViewModel(ProjectSession session, string folder, string name)
    {
        _session = session;
        Folder = folder;
        Name = name;
        ModsDirectory = session.Records.Data.Source.ModsDirectory;
        Presets = [.. ExportPresets.BuiltIn.Select((p, i) => new PresetChoice(p, i == 0))];
        var plans = Presets.Select(c => c.WhenAnyValue(x => x.IsChecked)).CombineLatest()
            .Select(_ => Chosen())
            .Select(chosen => Observable.FromAsync(() => Task.Run(() => PlanLines(session, chosen)))
                .Catch((Exception e) => Observable.Return(new PlanSummary([e.Message], false))));
        Observable.Switch(plans)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(p => Plan = p);
        Presets.Select(c => c.WhenAnyValue(x => x.IsChecked)).CombineLatest()
            .CombineLatest(this.WhenAnyValue(e => e.Folder, e => e.Zip, (folder, zip) => (folder, zip)), (_, target) => ModFolderWarning(target.folder, target.zip, Chosen().Count))
            .Subscribe(w => Warning = w);
        var ready = this.WhenAnyValue(e => e.Folder, e => e.Name, e => e.Plan, e => e.Warning, (f, n, p, w) => f.Length > 0 && n.Length > 0 && p.CanWrite && w is null);
        Export = ReactiveCommand.CreateFromTask(ExportAsync, ready);
        Preview = ReactiveCommand.CreateFromTask(PreviewAsync, ready);
        Preview.ThrownExceptions.Subscribe(e => (Output, Result) = ([], Formats.Format(Formats.ExportFailed, e.Message)));
        Export.ThrownExceptions.Subscribe(e => (Result, Problems) = (Formats.Format(Formats.ExportFailed, e.Message), []));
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

    /// <summary>Every preset, those to write checked.</summary>
    public IReadOnlyList<PresetChoice> Presets { get; }

    public bool Zip
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>A file for each plugin whose records the export changes, rather than one for all.</summary>
    public bool PerPlugin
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
    } = new([], false);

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

    // a mod manager reads a mod's files from its folder, not from an archive or a folder per preset inside it
    private string? ModFolderWarning(string folder, bool zip, int presets)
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
        if (!string.Equals(Path.GetDirectoryName(target), mods, StringComparison.Ordinal))
        {
            return null;
        }
        return zip ? Strings.ExportModFolderZip : presets > 1 ? Strings.ExportModFolderPresets : null;
    }

    private List<ExportPreset> Chosen() => [.. Presets.Where(c => c.IsChecked).Select(c => c.Preset)];

    private static PlanSummary PlanLines(ProjectSession session, IReadOnlyList<ExportPreset> presets)
    {
        var plans = presets.Select(p => (Preset: p, Plan: session.Plan(p))).ToList();
        if (plans.All(p => p.Plan.Assignments.Count == 0 && p.Plan.Unexpressed.Count == 0))
        {
            return new PlanSummary([Strings.ExportNothing], false);
        }
        string[] lines =
        [
            .. plans.SelectMany(p => (string[])
            [
                .. plans.Count > 1 ? [Formats.Format(Formats.ExportPresetHeader, p.Preset.Name)] : Array.Empty<string>(),
                .. p.Plan.Assignments.Select(a => Formats.Format(Formats.ExportPlanWriter, a.Writer.Info.DisplayName, a.Edits.Count)),
                .. p.Plan.Unexpressed.Count > 0 ? [Formats.Format(Formats.ExportUnexpressed, p.Plan.Unexpressed.Count)] : Array.Empty<string>(),
                .. session.RuntimeConflicts(p.Plan),
            ]),
        ];
        return new PlanSummary(lines, plans.Any(p => p.Plan.Assignments.Count > 0));
    }

    private async Task PreviewAsync()
    {
        var (presets, name, perPlugin) = (Chosen(), Name, PerPlugin);
        var (files, result) = await Task.Run(() => ExportPreview.Of(_session, presets, name, perPlugin)).ConfigureAwait(true);
        Output = files;
        SelectedOutput = files.Count > 0 ? files[0] : null;
        Problems = result.Problems;
    }

    private async Task ExportAsync()
    {
        var (presets, folder, name, zip, perPlugin) = (Chosen(), Folder, Name, Zip, PerPlugin);
        var result = await Task.Run(() => ExportRun.Write(_session, presets, folder, name, zip, perPlugin)).ConfigureAwait(true);
        Result = Formats.Format(Formats.ExportDone, string.Join(", ", result.Files.Select(f => Path.Combine(folder, f))));
        Problems = result.Problems;
    }
}

/// <param name="Lines">One per writer, then the Edits nothing can express.</param>
/// <param name="CanWrite">Some writer has Edits.</param>
internal sealed record PlanSummary(IReadOnlyList<string> Lines, bool CanWrite);
