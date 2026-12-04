// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Picks the folder each picked rule file goes in, for a framework that reads a folder per record type.</summary>
internal sealed class RuleFoldersViewModel : ReactiveObject
{
    /// <param name="framework">What the framework is called.</param>
    /// <param name="files">The files on disk.</param>
    /// <param name="folders">The folders they can go in, relative to the data folder.</param>
    public RuleFoldersViewModel(string framework, IReadOnlyList<string> files, IReadOnlyList<string> folders)
    {
        Title = Formats.Format(Formats.RuleFoldersTitle, framework);
        Hint = Formats.Format(Formats.RuleFoldersHint, framework);
        Folders = [.. folders.Select(f => new RuleFolderChoice(f))];
        Files = [.. files.Select(f => new RuleFolderRowViewModel(f, Folders))];
        this.WhenAnyValue(v => v.All).WhereNotNull().Subscribe(folder =>
        {
            foreach (var row in Files)
            {
                row.Folder = folder;
            }
        });
        var chosen = Observable.Merge(Files.Select(r => r.WhenAnyValue(f => f.Folder))).Select(_ => Files.All(f => f.Folder is not null)).StartWith(false);
        Choose = ReactiveCommand.Create(() => (IReadOnlyDictionary<string, string>?)Files.ToDictionary(f => f.File, f => f.Folder!.Path), chosen);
        Cancel = ReactiveCommand.Create(() => (IReadOnlyDictionary<string, string>?)null);
    }

    public string Title { get; }

    public string Hint { get; }

    public IReadOnlyList<RuleFolderChoice> Folders { get; }

    public IReadOnlyList<RuleFolderRowViewModel> Files { get; }

    /// <summary>A folder every file is set to when chosen.</summary>
    public RuleFolderChoice? All
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The folder chosen for each file on disk, so the dialog can close with them.</summary>
    public ReactiveCommand<Unit, IReadOnlyDictionary<string, string>?> Choose { get; }

    public ReactiveCommand<Unit, IReadOnlyDictionary<string, string>?> Cancel { get; }
}
