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
        this.WhenAnyValue(e => e.Preset).Subscribe(p => Plan = PlanLines(session, session.Plan(p)));
        var ready = this.WhenAnyValue(e => e.Folder, e => e.Name, e => e.Plan, (f, n, p) => f.Length > 0 && n.Length > 0 && p.CanWrite);
        Export = ReactiveCommand.CreateFromTask(ExportAsync, ready);
        Export.ThrownExceptions.Subscribe(e => (Result, Problems) = (Formats.Format(Formats.ExportFailed, e.Message), []));
        Browse = ReactiveCommand.CreateFromTask(async () =>
        {
            if (await PickFolder.Handle(Folder).ConfigureAwait(true) is { } picked)
            {
                Folder = picked;
            }
        });
        Close = ReactiveCommand.Create(() => { });
    }

    public ExportPreset Preset
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = ExportPresets.BuiltIn[0];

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

    public ReactiveCommand<Unit, Unit> Browse { get; }

    public ReactiveCommand<Unit, Unit> Close { get; }

    private static PlanSummary PlanLines(ProjectSession session, ExportPlan plan)
    {
        if (plan.Assignments.Count == 0 && plan.Unexpressed.Count == 0)
        {
            return new PlanSummary([Strings.ExportNothing], false);
        }
        string[] lines =
        [
            .. plan.Assignments.Select(a => Formats.Format(Formats.ExportPlanWriter, a.Writer.Info.DisplayName, a.Edits.Count)),
            .. plan.Unexpressed.Count > 0 ? [Formats.Format(Formats.ExportUnexpressed, plan.Unexpressed.Count)] : Array.Empty<string>(),
            .. session.RuntimeConflicts(plan),
        ];
        return new PlanSummary(lines, plan.Assignments.Count > 0);
    }

    private async Task ExportAsync()
    {
        var (preset, folder, name) = (Preset, Folder, Name);
        var result = await Task.Run(() => _session.Export(preset, folder, name)).ConfigureAwait(true);
        Result = Formats.Format(Formats.ExportDone, string.Join(", ", result.Files.Select(f => Path.Combine(folder, f))));
        Problems = result.Problems;
    }
}

/// <param name="Lines">One per writer, then the Edits nothing can express.</param>
/// <param name="CanWrite">Some writer has Edits.</param>
internal sealed record PlanSummary(IReadOnlyList<string> Lines, bool CanWrite);
