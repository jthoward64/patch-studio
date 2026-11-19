// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Picks an active plugin and loads its overrides into the project as Edits.</summary>
internal sealed class ImportViewModel : ReactiveObject
{
    private readonly IReadOnlyList<ModKey> _all;

    /// <param name="session">The project.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    public ImportViewModel(ProjectSession session, Func<IReadOnlyList<ProjectAction>, Task> act)
    {
        _all = [.. session.Records.Data.LoadOrder.Active.Select(p => p.ModKey)];
        Plugins = _all;
        this.WhenAnyValue(i => i.Search).Subscribe(s => Plugins = [.. _all.Where(p => p.FileName.String.Contains(s.Trim(), StringComparison.OrdinalIgnoreCase))]);
        Import = ReactiveCommand.CreateFromTask(async () =>
        {
            var plugin = Selected!.Value;
            await ApplyAsync(await Task.Run(() => EspImporter.Import(session.Records, plugin)).ConfigureAwait(true)).ConfigureAwait(true);
        }, this.WhenAnyValue(i => i.Selected).Select(s => s is not null));
        Import.IsExecuting.Subscribe(on => Working = on);
        Import.ThrownExceptions.Subscribe(e => (Result, Carried) = (ProblemText.Of(e), []));

        async Task ApplyAsync(ImportResult result)
        {
            await act(result.Actions).ConfigureAwait(true);
            Result = Formats.Format(Formats.ImportDone, result.Actions.Count);
            Carried = [.. result.Carried.Select(c => ProblemText.Of(c))];
        }
        Close = ReactiveCommand.Create(() => { });
    }

    /// <summary>Whether the plugin is being read and its Edits applied.</summary>
    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<ModKey> Plugins
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ModKey? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string? Result
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the plugin changes that no Edit covers.</summary>
    public IReadOnlyList<string> Carried
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            HasCarried = value.Count > 0;
        }
    } = [];

    public bool HasCarried
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Import { get; }

    public ReactiveCommand<Unit, Unit> Close { get; }
}
