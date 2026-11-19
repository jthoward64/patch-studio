// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>Edits a source whose profile is one of the profile folders under a path entered.</summary>
internal abstract class ProfileEditorViewModel : SourceEditorViewModel
{
    /// <param name="readOnly">Whether the source is shown but not changed.</param>
    /// <param name="profiled">The path the profiles are under.</param>
    /// <param name="profile">The profile picked.</param>
    /// <param name="profiles">The profiles under a path, read from disk.</param>
    /// <param name="settle">Times the wait for typing to stop.</param>
    protected ProfileEditorViewModel(bool readOnly, PathFieldViewModel profiled, string? profile, Func<string, IEnumerable<string>> profiles, IScheduler settle)
        : base(readOnly)
    {
        Profiled = profiled;
        Profile = profile;
        Profiles = Read(profiled.OrNull, profiles);
        // a path being typed is read once typing stops; a path that cannot be read offers no profiles
        profiled.WhenAnyValue(f => f.OrNull).Skip(1).Throttle(Settling.Delay, settle)
            .Latest((path, _) => Task.Run(() => Read(path, profiles)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => Profiles = a.Result ?? []);
    }

    public IReadOnlyList<string> Profiles
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Profile
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The path the profiles are under.</summary>
    protected PathFieldViewModel Profiled { get; }

    private static IReadOnlyList<string> Read(string? path, Func<string, IEnumerable<string>> profiles) => path is null ? [] : [.. profiles(path)];
}
