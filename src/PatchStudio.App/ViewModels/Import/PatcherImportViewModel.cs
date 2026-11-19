// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Runs a patcher's importer, bringing what a mod keeps into the project as one undo step.</summary>
internal sealed class PatcherImportViewModel : ImportDialogViewModel
{
    /// <param name="importer">What brings the Edits in.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    public PatcherImportViewModel(IImporter importer, Func<IReadOnlyList<ProjectAction>, Task> act)
    {
        Title = Formats.Format(Formats.PatcherImportTitle, importer.Info.Name);
        Description = importer.Info.Description ?? "";
        Imports(async () =>
        {
            if (!(await Task.Run(() => PatcherImport.Run(importer)).ConfigureAwait(true)).TryGet(out var result, out var problem))
            {
                (Result, Skipped) = (ProblemText.Of(problem), []);
                return;
            }
            await act(result.Actions).ConfigureAwait(true);
            Result = Formats.Format(Formats.PatcherImportDone, result.Actions.Count);
            Skipped = [.. result.Carried.Select(c => ProblemText.Of(c))];
        });
    }

    public string Title { get; }

    public string Description { get; }

    /// <summary>What the importer found but could not bring in, and why.</summary>
    public IReadOnlyList<string> Skipped
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    protected override void Failed(Exception error)
    {
        base.Failed(error);
        Skipped = [];
    }
}
