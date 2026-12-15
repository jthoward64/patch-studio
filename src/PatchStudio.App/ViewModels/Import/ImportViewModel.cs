// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Picks an active plugin and loads its overrides into the project as Edits.</summary>
internal sealed class ImportViewModel : ImportDialogViewModel
{
    private readonly IReadOnlyList<ModKey> _all;

    /// <param name="session">The project.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    public ImportViewModel(ProjectSession session, Func<IReadOnlyList<ProjectAction>, Task> act)
    {
        _all = [.. session.Records.Data.LoadOrder.Active.Select(p => p.ModKey)];
        Plugins = _all;
        this.WhenAnyValue(i => i.Search).Subscribe(s => Plugins = [.. _all.Where(p => p.FileName.String.Contains(s.Trim(), StringComparison.OrdinalIgnoreCase))]);
        Imports(async () =>
        {
            var plugin = Selected!.Value;
            await ApplyAsync(await Task.Run(() => EspImporter.Import(session.Records, plugin)).ConfigureAwait(true)).ConfigureAwait(true);
        }, this.WhenAnyValue(i => i.Selected).Select(s => s is not null));

        async Task ApplyAsync(ImportResult result)
        {
            await act(result.Actions).ConfigureAwait(true);
            Result = Formats.Format(Formats.ImportDone, result.Actions.Count);
            Carried = [.. result.Carried.Select(c => ProblemText.Of(c))];
            Unreadable = [.. result.Unreadable.Select(r => Formats.Format(Formats.ImportUnreadableRecord, r.EditorId ?? "", r.Record))];
        }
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

    /// <summary>What the plugin changes that no Edit covers.</summary>
    public IReadOnlyList<string> Carried
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasCarried));
        }
    } = [];

    public bool HasCarried => Carried.Count > 0;

    /// <summary>The records the plugin overrides that cannot be read in full, left out.</summary>
    public IReadOnlyList<string> Unreadable
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasUnreadable));
        }
    } = [];

    public bool HasUnreadable => Unreadable.Count > 0;

    protected override void Failed(Exception error)
    {
        base.Failed(error);
        Carried = [];
        Unreadable = [];
    }
}
