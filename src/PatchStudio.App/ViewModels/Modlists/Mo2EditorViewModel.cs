// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

internal sealed class Mo2EditorViewModel : SourceEditorViewModel
{
    public Mo2EditorViewModel(Mo2Profile? source, bool readOnly, Interaction<PathRequest, string?> picker)
        : base(readOnly)
    {
        Instance = new PathFieldViewModel(Strings.FieldMo2Instance, folder: false, !readOnly, picker, source?.Instance);
        Profile = source?.Profile;
        Instance.WhenAnyValue(f => f.OrNull).Subscribe(ini => Profiles = ini is null ? [] : [.. ProfileFolders.ForMo2(ini)]);
    }

    public override string Kind => Strings.SourceMo2;

    public PathFieldViewModel Instance { get; }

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
        Instance.OrNull is { } ini && Profile is { Length: > 0 } profile ? new Mo2Profile(ini, profile) : null;

    protected override IObservable<Unit> Edited =>
        Instance.Edited.Merge(this.WhenAnyValue(e => e.Profile).Select(_ => Unit.Default));
}
