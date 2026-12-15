// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A target a new layer can have.</summary>
/// <param name="Target">The writer ID.</param>
/// <param name="Name">What it is called.</param>
internal sealed record LayerTarget(string Target, string Name);

/// <summary>A row of the layers panel.</summary>
internal abstract class LayerTreeRow : ReactiveObject
{
    public abstract string Name { get; }

    public IReadOnlyList<LayerTreeRow> Children { get; init; } = [];
}

/// <summary>A section of the stack: one target's layers, between the installed files its framework reads before and after them.</summary>
internal sealed class LayerSectionRow(string target, string name, LayerTarget? adds = null) : LayerTreeRow
{
    public string Target => target;

    /// <summary>The type a new layer in the section takes; null when no installed patcher writes it.</summary>
    public LayerTarget? Adds => adds;

    public override string Name => name;

    public bool IsExpanded { get; set; } = true;
}

/// <summary>A layer of the project's.</summary>
/// <param name="id">The layer's ID.</param>
/// <param name="name">What the user calls it.</param>
/// <param name="target">Its target's writer ID.</param>
/// <param name="active">Whether edits go into it.</param>
/// <param name="enabled">Whether it counts.</param>
/// <param name="enable">Switches it on or off.</param>
internal sealed class LayerRow(string id, string name, string target, bool active, bool enabled, Action<string, bool> enable) : LayerTreeRow
{
    public string Id => id;

    public override string Name => name;

    public string Target => target;

    public bool IsActive => active;

    /// <summary>What made the layer, for a generated one; null for a layer made by hand.</summary>
    public LayerRun? Run { get; init; }

    /// <summary>Whether it is a Recipe run's layer, which can be run again.</summary>
    public bool Reruns => Run is { } run && !run.Generator.StartsWith("import:", StringComparison.Ordinal);

    public bool IsEnabled
    {
        get => enabled;
        set
        {
            if (value != enabled)
            {
                enable(id, value);
            }
        }
    }
}

/// <summary>A folder of layers.</summary>
internal sealed class FolderRow(string id, string name) : LayerTreeRow
{
    public string Id => id;

    public override string Name => name;

    public bool IsExpanded { get; set; } = true;
}

/// <summary>Installed files a framework reads, read only, collapsed until opened.</summary>
internal sealed class InstalledRow(string name, IReadOnlyList<string> files) : LayerTreeRow
{
    public override string Name => name;

    public IReadOnlyList<string> Files => files;
}

/// <summary>The project's layers by section in the order the game applies them, each changed as one undo step.</summary>
internal sealed class LayersViewModel : ReactiveObject, IDisposable
{
    private readonly Func<ProjectSession?> _session;
    private readonly Func<Project> _project;
    private readonly Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> _change;
    private readonly IDisposable _refresh;

    /// <param name="session">The open project; null until it opens, or when no modlist is bound.</param>
    /// <param name="project">The project as it stands, its layers shown read only while there is no session.</param>
    /// <param name="change">Runs a change to the project as the project view does, offering another layer when one is refused.</param>
    /// <param name="changed">Ticks after each change to the project.</param>
    /// <param name="rerun">Runs a Recipe run's layer again, every record or only the changed ones.</param>
    public LayersViewModel(
        Func<ProjectSession?> session, Func<Project> project, Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change, IObservable<Unit> changed,
        Func<string, bool, Task>? rerun = null)
    {
        Rerun = ReactiveCommand.CreateFromTask<LayerRow>(r => rerun?.Invoke(r.Id, false) ?? Task.CompletedTask);
        RerunChanged = ReactiveCommand.CreateFromTask<LayerRow>(r => rerun?.Invoke(r.Id, true) ?? Task.CompletedTask);
        (_session, _project, _change) = (session, project, change);
        _refresh = changed.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Refresh());
        Add = ReactiveCommand.CreateFromTask<LayerTarget>(t => Edit(p => LayerOperations.Add(p, new RulesLayer(LayerOperations.NewId(p), t.Name, t.Target))));
        Activate = ReactiveCommand.CreateFromTask<LayerRow>(r => Edit(p => LayerOperations.Activate(p, r.Id)));
        Delete = ReactiveCommand.CreateFromTask<LayerRow>(r => Edit(p => LayerOperations.Delete(p, r.Id)));
        MoveUp = ReactiveCommand.CreateFromTask<LayerRow>(r => Edit(p => LayerOperations.MoveWithin(p, r.Id, 1)));
        MoveDown = ReactiveCommand.CreateFromTask<LayerRow>(r => Edit(p => LayerOperations.MoveWithin(p, r.Id, -1)));
        Rename = ReactiveCommand.CreateFromTask<LayerRow>(async r =>
        {
            if (await Named(Strings.LayersRenameTitle, r.Name).ConfigureAwait(true) is { } name)
            {
                await Edit(p => LayerOperations.Rename(p, r.Id, name)).ConfigureAwait(true);
            }
        });
        NewFolder = ReactiveCommand.CreateFromTask<LayerRow>(async r =>
        {
            if (await Named(Strings.LayersFolderTitle, Strings.LayersFolderName).ConfigureAwait(true) is { } name)
            {
                await Edit(p => LayerOperations.NewFolder(p, r.Id, name)).ConfigureAwait(true);
            }
        });
        RenameFolder = ReactiveCommand.CreateFromTask<FolderRow>(async f =>
        {
            if (await Named(Strings.LayersFolderTitle, f.Name).ConfigureAwait(true) is { } name)
            {
                await Edit(p => LayerOperations.RenameFolder(p, f.Id, name)).ConfigureAwait(true);
            }
        });
        RemoveFolder = ReactiveCommand.CreateFromTask<FolderRow>(f => Edit(p => LayerOperations.RemoveFolder(p, f.Id)));
        Retype = ReactiveCommand.CreateFromTask<(LayerRow Layer, LayerTarget Target)>(RetypeAsync);
        Drop = ReactiveCommand.CreateFromTask<(string Layer, string Onto, LayerDrop Where)>(d => Edit(p => d.Where switch
        {
            LayerDrop.Above => LayerOperations.MoveAbove(p, d.Layer, d.Onto),
            LayerDrop.Below => LayerOperations.MoveBelow(p, d.Layer, d.Onto),
            _ => LayerOperations.MoveInto(p, d.Layer, d.Onto),
        }));
        Observable.Merge(
                Add.ThrownExceptions, Activate.ThrownExceptions, Delete.ThrownExceptions, Rerun.ThrownExceptions, RerunChanged.ThrownExceptions, MoveUp.ThrownExceptions,
                MoveDown.ThrownExceptions, Rename.ThrownExceptions, NewFolder.ThrownExceptions, RenameFolder.ThrownExceptions, RemoveFolder.ThrownExceptions, Retype.ThrownExceptions, Drop.ThrownExceptions)
            .Subscribe(e => Error = ProblemText.Of(e));
        Refresh();
    }

    /// <summary>The sections in the order the game applies them.</summary>
    public IReadOnlyList<LayerSectionRow> Sections
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The targets a new layer can have: the plugin, then each installed framework's.</summary>
    public IReadOnlyList<LayerTarget> Targets
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Why the last change could not be made; null when it was.</summary>
    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<LayerTarget, Unit> Add { get; }

    public ReactiveCommand<LayerRow, Unit> Activate { get; }

    public ReactiveCommand<LayerRow, Unit> Delete { get; }

    /// <summary>Runs a Recipe run's layer again on every record it was asked about.</summary>
    public ReactiveCommand<LayerRow, Unit> Rerun { get; }

    /// <summary>Runs a Recipe run's layer again on the records whose reads changed.</summary>
    public ReactiveCommand<LayerRow, Unit> RerunChanged { get; }

    public ReactiveCommand<LayerRow, Unit> MoveUp { get; }

    public ReactiveCommand<LayerRow, Unit> MoveDown { get; }

    public ReactiveCommand<LayerRow, Unit> Rename { get; }

    public ReactiveCommand<LayerRow, Unit> NewFolder { get; }

    public ReactiveCommand<FolderRow, Unit> RenameFolder { get; }

    public ReactiveCommand<FolderRow, Unit> RemoveFolder { get; }

    public ReactiveCommand<(LayerRow Layer, LayerTarget Target), Unit> Retype { get; }

    /// <summary>Moves a layer dropped on a row of its section: above or below a layer, or into a folder.</summary>
    public ReactiveCommand<(string Layer, string Onto, LayerDrop Where), Unit> Drop { get; }

    /// <summary>Asks for a name, starting from the one given: true to use it.</summary>
    public Interaction<EditValueViewModel, bool> AskName { get; } = new();

    /// <summary>Asks whether to retype a layer whose content the new type cannot all hold, saying what moves: true to go on.</summary>
    public Interaction<Confirmation, bool> AskRetype { get; } = new();

    /// <summary>Whether the layer can be dropped on the row: the row is a layer or folder of the same section.</summary>
    public bool CanDrop(string layer, string onto) => Sections.FirstOrDefault(s => Contains(s, layer)) is { } section && Contains(section, onto) && layer != onto;

    public void Dispose() => _refresh.Dispose();

    private async Task RetypeAsync((LayerRow Layer, LayerTarget Target) retype)
    {
        if (_session() is not { } session || retype.Layer.Target == retype.Target.Target)
        {
            return;
        }
        var (rules, records, into) = session.RetypeMoves([retype.Layer.Id], retype.Target.Target);
        if ((rules > 0 || records > 0)
            && !await AskRetype.AskAsync(new Confirmation(
                Strings.LayersRetypeTitle, Formats.Format(Formats.LayersRetypeIntro, retype.Target.Name, rules, records, NameOf(session, into!)), Strings.LayersRetypeConfirm)).ConfigureAwait(true))
        {
            return;
        }
        await _change((s, _) => s.Retype([retype.Layer.Id], retype.Target.Target)).ConfigureAwait(true);
    }

    private async Task<string?> Named(string title, string start)
    {
        var asked = new EditValueViewModel(title, EditValueKind.Typed, []) { Text = start };
        return await AskName.AskAsync(asked).ConfigureAwait(true) && asked.Text.Trim() is { Length: > 0 } name ? name : null;
    }

    private Task Edit(Func<Project, Project> change)
    {
        Error = null;
        return _session() is null ? Task.CompletedTask : _change((s, p) => s.Edit(change, p));
    }

    /// <summary>Reads the layers again, as when the project opens.</summary>
    public void Refresh()
    {
        var session = _session();
        var project = session?.Project ?? _project();
        var byId = project.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        Targets = session is null ? [] : [new(EspWriter.Id, Strings.WriterPlugin), .. session.Patchers.Writers.Select(w => new LayerTarget(w.Info.Id, WriterText.Name(w.Info)))];
        LayerTreeRow Row(StackItem item) => item switch
        {
            LayerItem l when byId.TryGetValue(l.Layer, out var layer) =>
                new LayerRow(layer.Id, layer.Name, layer.Target, project.ActiveLayer == layer.Id, l.Enabled, (id, on) => _ = Edit(p => LayerOperations.SetEnabled(p, id, on)))
                {
                    Run = layer.Run,
                },
            FolderItem f => new FolderRow(f.Id, f.Name) { Children = [.. f.Items.Select(Row)] },
            _ => throw new ArgumentException($"No row for {item}", nameof(item)),
        };
        var sections = (session?.LayerSections() ?? LayerSections.Of(project, null, [])).Reverse().ToList();
        if (session is null)
        {
            Sections = [.. sections.Select(s => new LayerSectionRow(s.Target, s.Target == EspWriter.Id ? Strings.WriterPlugin : s.Target) { Children = [.. s.Items.Reverse().Select(Row)] })];
            return;
        }
        IReadOnlyList<string> plugins = [.. session.Records.Data.LoadOrder.Active.Select(p => p.ModKey.FileName.String)];
        Sections =
        [
            .. sections.Select(s => new LayerSectionRow(
                s.Target, s.Target == EspWriter.Id ? Strings.WriterPlugin : s.Writer is { } w ? WriterText.Name(w) : s.Target, Targets.FirstOrDefault(t => t.Target == s.Target))
            {
                Children = [.. s.Items.Reverse().Select(Row)],
            }),
        ];
        _ = Task.Run(() => sections.Select(s => (s, session.InstalledAround(s))).ToList()).ContinueWith(
            t =>
            {
                if (t.IsCompletedSuccessfully && ReferenceEquals(_session(), session))
                {
                    Sections = [.. Sections.Zip(t.Result, (row, found) => WithInstalled(row, found.s, found.Item2, plugins))];
                }
            },
            TaskScheduler.FromCurrentSynchronizationContext());
    }

    // the section with its installed files around its layers, the top of the list the last read
    private static LayerSectionRow WithInstalled(
        LayerSectionRow row, LayerSection section, (IReadOnlyList<Core.Import.RuleFile> Below, IReadOnlyList<Core.Import.RuleFile> Above) installed, IReadOnlyList<string> plugins)
    {
        static IReadOnlyList<string> Files(IEnumerable<Core.Import.RuleFile> files) => [.. files.Select(f => f.Mod is { } mod ? Punctuation.Labeled(mod, f.Path) : f.Path)];
        LayerTreeRow[] above = installed.Above.Count > 0 ? [new InstalledRow(Strings.LayersInstalledAfter, Files(installed.Above))] : [];
        LayerTreeRow[] below = section.Target == EspWriter.Id ? [new InstalledRow(Strings.LayersLoadOrder, [.. plugins.Reverse()])]
            : installed.Below.Count > 0 ? [new InstalledRow(installed.Above.Count > 0 ? Strings.LayersInstalledBefore : Strings.LayersInstalled, Files(installed.Below))]
            : [];
        return new LayerSectionRow(row.Target, row.Name, row.Adds) { Children = [.. above, .. row.Children.Where(c => c is not InstalledRow), .. below] };
    }

    private static string NameOf(ProjectSession session, string target) =>
        target == EspWriter.Id ? Strings.WriterPlugin : session.Patchers.Writers.FirstOrDefault(w => w.Info.Id == target) is { } w ? WriterText.Name(w.Info) : target;

    private static bool Contains(LayerTreeRow row, string id) =>
        row.Children.Any(c => (c is LayerRow l && l.Id == id) || (c is FolderRow f && (f.Id == id || Contains(f, id))));
}

/// <summary>Where a dragged layer goes relative to the row it is dropped on.</summary>
internal enum LayerDrop
{
    Above,
    Below,
    Into,
}
