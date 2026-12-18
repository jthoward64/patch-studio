// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>The programs Synthesis patchers need: which are missing, and where to get them.</summary>
internal sealed class SynthesisToolsViewModel : ReactiveObject
{
    /// <summary>Flathub's .NET SDK as the Flatpak's manifest takes it.</summary>
    public const string Extension = "org.freedesktop.Sdk.Extension.dotnet11";

    /// <summary>Installs the extension, at the branch the manifest takes.</summary>
    public const string InstallCommand = $"flatpak install flathub {Extension}//26.08";

    /// <param name="found">What was found.</param>
    /// <param name="find">Looks again.</param>
    /// <param name="gitNeeded">Whether the patcher is from a repository, so nothing can go on without git.</param>
    /// <param name="inFlatpak">Whether the app runs in its Flatpak, which brings git and takes .NET from an extension it only sees once started again.</param>
    /// <param name="onWindows">Whether folders are mounted with WinFsp rather than FUSE.</param>
    public SynthesisToolsViewModel(PatcherTools found, Func<PatcherTools> find, bool gitNeeded, bool inFlatpak, bool onWindows)
    {
        (Found, GitNeeded, InFlatpak, OnWindows) = (found, gitNeeded, inFlatpak, onWindows);
        CheckAgain = ReactiveCommand.CreateFromTask(async () => Found = await Task.Run(find).ConfigureAwait(true));
    }

    public static Uri DotnetPage { get; } = new("https://dotnet.microsoft.com/download");

    public static Uri GitPage { get; } = new("https://git-scm.com/downloads");

    public static Uri WinFspPage { get; } = new("https://winfsp.dev/rel/");

    // with no slashes, as a host would lose its capitals
    public static Uri SoftwareCenterPage { get; } = new($"appstream:{Extension}");

    public PatcherTools Found
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Sdk));
            this.RaisePropertyChanged(nameof(Git));
            this.RaisePropertyChanged(nameof(Mounts));
            this.RaisePropertyChanged(nameof(OffersDotnet));
            this.RaisePropertyChanged(nameof(OffersGit));
            this.RaisePropertyChanged(nameof(OffersExtension));
            this.RaisePropertyChanged(nameof(OffersWinFsp));
            this.RaisePropertyChanged(nameof(CanContinue));
        }
    }

    public bool GitNeeded { get; }

    public bool InFlatpak { get; }

    public bool OnWindows { get; }

    /// <summary>What mounts folders here.</summary>
    public string Mounter => OnWindows ? "WinFsp" : "FUSE";

    /// <summary>What was found of the .NET SDK.</summary>
    public string Sdk => Found switch
    {
        { Sdk: null } => Strings.SynthesisToolsMissing,
        { Builds: true } => Formats.Format(Formats.SynthesisToolsFoundVersion, Found.Sdk),
        _ => Formats.Format(Formats.SynthesisToolsOld, Found.Sdk, PatcherTools.NeededSdk),
    };

    /// <summary>What was found of git.</summary>
    public string Git => Found.Git ? Strings.SynthesisToolsFound : GitNeeded ? Strings.SynthesisToolsMissing : Strings.SynthesisToolsMissingGit;

    /// <summary>What was found of what mounts folders.</summary>
    public string Mounts => Found.Mounts ? Strings.SynthesisToolsFound : OnWindows ? Strings.SynthesisToolsMissingWinFsp : Strings.SynthesisToolsMissingFuse;

    public bool OffersDotnet => !InFlatpak && !Found.Builds;

    public bool OffersGit => !InFlatpak && !Found.Git;

    public bool OffersExtension => InFlatpak && !Found.Builds;

    public bool OffersWinFsp => OnWindows && !Found.Mounts;

    /// <summary>Whether what is there is enough to go on.</summary>
    public bool CanContinue => Enough(Found, GitNeeded);

    /// <summary>Looks for the programs again.</summary>
    public ReactiveCommand<Unit, PatcherTools> CheckAgain { get; }

    /// <summary>Whether the programs build and run a patcher, and fetch it when it needs git.</summary>
    public static bool Enough(PatcherTools found, bool git) => found.Builds && found.Mounts && (found.Git || !git);
}
