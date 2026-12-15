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
    /// <param name="generator">Names the importer for the layer it makes, such as <c>import:okt</c>.</param>
    /// <param name="target">The writer whose layer the import goes into.</param>
    /// <param name="generate">Puts what the importer gives into a new generated layer.</param>
    public PatcherImportViewModel(IImporter importer, string generator, string target, Func<GeneratedStep, Task> generate)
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
            if (result.Actions.Count > 0)
            {
                await generate(new GeneratedStep(importer.Info.Name, target, LayerRun.Imported(generator, new Dictionary<string, object>()), result.Actions)).ConfigureAwait(true);
            }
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
