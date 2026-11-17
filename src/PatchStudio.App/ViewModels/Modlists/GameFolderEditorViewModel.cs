// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>The fields shared by sources that read a game folder directly.</summary>
internal abstract class GameFolderEditorViewModel(
    GameRelease? release, string? gameDirectory, string? pluginsFile, string? iniDirectory, bool readOnly, Interaction<PathRequest, string?> picker)
    : SourceEditorViewModel(readOnly)
{

    public static IReadOnlyList<GameOption> Games => GameOption.All;

    public GameOption? Game
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = GameOption.All.FirstOrDefault(g => g.Release == release);

    public PathFieldViewModel GameDirectory { get; } = new(Strings.FieldGameDirectory, folder: true, !readOnly, picker, gameDirectory);

    public PathFieldViewModel PluginsFile { get; } = new(Strings.FieldPluginsFile, folder: false, !readOnly, picker, pluginsFile);

    public PathFieldViewModel IniDirectory { get; } = new(Strings.FieldIniDirectory, folder: true, !readOnly, picker, iniDirectory);

    /// <summary>Only for sources that resolve Windows paths.</summary>
    public virtual PathFieldViewModel? WinePrefix => null;

    protected override IObservable<Unit> Edited =>
        GameDirectory.Edited.Merge(PluginsFile.Edited).Merge(IniDirectory.Edited).Merge(this.WhenAnyValue(e => e.Game).Select(_ => Unit.Default));

    /// <returns>The required fields, when all are filled in.</returns>
    protected (GameRelease Release, string GameDirectory, string PluginsFile)? Required =>
        Game is { } game && GameDirectory.OrNull is { } directory && PluginsFile.OrNull is { } plugins ? (game.Release, directory, plugins) : null;
}
