// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Modlists;

internal sealed class VortexEditorViewModel(VortexDeployment? source, bool readOnly, Interaction<PathRequest, string?> picker)
    : GameFolderEditorViewModel(source?.Release, source?.GameDirectory, source?.PluginsFile, source?.IniDirectory, readOnly, picker)
{
    private readonly PathFieldViewModel _winePrefix = new(Strings.FieldWinePrefix, folder: true, !readOnly, picker, source?.WinePrefix);

    public override string Kind => Strings.SourceVortex;

    public override PathFieldViewModel WinePrefix => _winePrefix;

    public override ModlistSource? Current =>
        Required is var (release, directory, plugins)
            ? new VortexDeployment(release, directory, plugins, WinePrefix.OrNull, IniDirectory.OrNull)
            : null;

    protected override IObservable<Unit> Edited => base.Edited.Merge(WinePrefix.Edited);
}
