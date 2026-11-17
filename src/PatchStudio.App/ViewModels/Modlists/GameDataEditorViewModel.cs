// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Modlists;

internal sealed class GameDataEditorViewModel(GameDataFolder? source, bool readOnly, Interaction<PathRequest, string?> picker)
    : GameFolderEditorViewModel(source?.Release, source?.GameDirectory, source?.PluginsFile, source?.IniDirectory, readOnly, picker)
{
    public override string Kind => Strings.SourceGameData;

    public override ModlistSource? Current =>
        Required is var (release, directory, plugins) ? new GameDataFolder(release, directory, plugins, IniDirectory.OrNull) : null;
}
