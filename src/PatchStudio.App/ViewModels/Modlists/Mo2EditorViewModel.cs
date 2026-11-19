// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Modlists;

internal sealed class Mo2EditorViewModel(Mo2Profile? source, bool readOnly, Interaction<PathRequest, string?> picker, IScheduler settle)
    : ProfileEditorViewModel(readOnly, new PathFieldViewModel(Strings.FieldMo2Instance, folder: false, !readOnly, picker, source?.Instance), source?.Profile, ProfileFolders.ForMo2, settle)
{
    public override string Kind => Strings.SourceMo2;

    public PathFieldViewModel Instance => Profiled;

    public override ModlistSource? Current =>
        Instance.OrNull is { } ini && Profile is { Length: > 0 } profile ? new Mo2Profile(ini, profile) : null;

    protected override IObservable<Unit> Edited =>
        Instance.Edited.Merge(this.WhenAnyValue(e => e.Profile).Select(_ => Unit.Default));
}
