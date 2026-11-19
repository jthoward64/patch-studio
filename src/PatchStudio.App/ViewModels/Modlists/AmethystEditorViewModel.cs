// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Modlists;

internal sealed class AmethystEditorViewModel(AmethystProfile? source, bool readOnly, Interaction<PathRequest, string?> picker, IScheduler settle)
    : ProfileEditorViewModel(readOnly, new PathFieldViewModel(Strings.FieldStaging, folder: true, !readOnly, picker, source?.StagingDirectory), source?.Profile, ProfileFolders.ForAmethyst, settle)
{
    public override string Kind => Strings.SourceAmethyst;

    public PathFieldViewModel Staging => Profiled;

    public PathFieldViewModel Config { get; } = new(Strings.FieldAmethystConfig, folder: true, !readOnly, picker, source?.ConfigDirectory);

    public override ModlistSource? Current =>
        Staging.OrNull is { } staging && Profile is { Length: > 0 } profile ? new AmethystProfile(staging, profile, Config.OrNull) : null;

    protected override IObservable<Unit> Edited =>
        Staging.Edited.Merge(Config.Edited).Merge(this.WhenAnyValue(e => e.Profile).Select(_ => Unit.Default));
}
