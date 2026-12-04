// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>A picked rule file and the folder chosen for it.</summary>
/// <param name="file">The file on disk.</param>
/// <param name="folders">The folders it can go in.</param>
internal sealed class RuleFolderRowViewModel(string file, IReadOnlyList<RuleFolderChoice> folders) : ReactiveObject
{
    public string File => file;

    public string Name { get; } = Path.GetFileName(file);

    public IReadOnlyList<RuleFolderChoice> Folders => folders;

    /// <summary>Where it goes; null until chosen.</summary>
    public RuleFolderChoice? Folder
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
