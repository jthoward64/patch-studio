// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

internal sealed class AmethystEditorViewModel : SourceEditorViewModel
{
    public AmethystEditorViewModel(AmethystProfile? source, bool readOnly, Interaction<PathRequest, string?> picker)
        : base(readOnly)
    {
        Staging = new PathFieldViewModel(Strings.FieldStaging, folder: true, !readOnly, picker, source?.StagingDirectory);
        Config = new PathFieldViewModel(Strings.FieldAmethystConfig, folder: true, !readOnly, picker, source?.ConfigDirectory);
        Profile = source?.Profile;
        Staging.WhenAnyValue(f => f.OrNull).Subscribe(staging => Profiles = staging is null ? [] : [.. ProfileFolders.ForAmethyst(staging)]);
    }

    public override string Kind => Strings.SourceAmethyst;

    public PathFieldViewModel Staging { get; }

    public PathFieldViewModel Config { get; }

    public IReadOnlyList<string> Profiles
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public string? Profile
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public override ModlistSource? Current =>
        Staging.OrNull is { } staging && Profile is { Length: > 0 } profile ? new AmethystProfile(staging, profile, Config.OrNull) : null;

    protected override IObservable<Unit> Edited =>
        Staging.Edited.Merge(Config.Edited).Merge(this.WhenAnyValue(e => e.Profile).Select(_ => Unit.Default));
}
