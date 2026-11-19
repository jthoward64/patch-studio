// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Modlists;

internal static class SourceEditors
{
    /// <param name="source">The source to edit.</param>
    /// <param name="readOnly">Whether it is shown but not changed.</param>
    /// <param name="picker">Picks a path.</param>
    /// <param name="settle">Times the wait for typing to stop.</param>
    public static SourceEditorViewModel For(ModlistSource source, bool readOnly, Interaction<PathRequest, string?> picker, IScheduler settle) => source switch
    {
        Mo2Profile s => new Mo2EditorViewModel(s, readOnly, picker, settle),
        AmethystProfile s => new AmethystEditorViewModel(s, readOnly, picker, settle),
        VortexDeployment s => new VortexEditorViewModel(s, readOnly, picker),
        GameDataFolder s => new GameDataEditorViewModel(s, readOnly, picker),
    };

    /// <summary>The kinds of modlist the user can add, with an empty editor for each.</summary>
    public static IReadOnlyList<NewModlistOption> New { get; } =
    [
        new(Strings.SourceMo2, (picker, settle) => new Mo2EditorViewModel(null, readOnly: false, picker, settle)),
        new(Strings.SourceAmethyst, (picker, settle) => new AmethystEditorViewModel(null, readOnly: false, picker, settle)),
        new(Strings.SourceVortex, (picker, _) => new VortexEditorViewModel(null, readOnly: false, picker)),
        new(Strings.SourceGameData, (picker, _) => new GameDataEditorViewModel(null, readOnly: false, picker)),
    ];
}
