// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Modlists;

internal static class SourceEditors
{
    public static SourceEditorViewModel For(ModlistSource source, bool readOnly, Interaction<PathRequest, string?> picker) => source switch
    {
        Mo2Profile s => new Mo2EditorViewModel(s, readOnly, picker),
        AmethystProfile s => new AmethystEditorViewModel(s, readOnly, picker),
        VortexDeployment s => new VortexEditorViewModel(s, readOnly, picker),
        GameDataFolder s => new GameDataEditorViewModel(s, readOnly, picker),
    };

    /// <summary>The kinds of modlist the user can add, with an empty editor for each.</summary>
    public static IReadOnlyList<NewModlistOption> New { get; } =
    [
        new(Strings.SourceMo2, picker => new Mo2EditorViewModel(null, readOnly: false, picker)),
        new(Strings.SourceAmethyst, picker => new AmethystEditorViewModel(null, readOnly: false, picker)),
        new(Strings.SourceVortex, picker => new VortexEditorViewModel(null, readOnly: false, picker)),
        new(Strings.SourceGameData, picker => new GameDataEditorViewModel(null, readOnly: false, picker)),
    ];
}
