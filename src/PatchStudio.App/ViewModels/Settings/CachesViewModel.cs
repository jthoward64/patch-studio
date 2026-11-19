// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using PatchStudio.Core.Caching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>What PatchStudio keeps between sessions in its cache folder, and clearing it.</summary>
internal sealed class CachesViewModel : ReactiveObject
{
    private readonly string _root;

    /// <param name="root">The cache folder.</param>
    /// <param name="forgetOpen">Makes the open project forget what it keeps, so it writes none of it back.</param>
    public CachesViewModel(string root, Action forgetOpen)
    {
        _root = root;
        Summary = Describe();
        Clear = ReactiveCommand.CreateFromTask(async () =>
        {
            forgetOpen();
            var left = await Task.Run(() => CacheFolder.Clear(root)).ConfigureAwait(true);
            Left = left.Count == 0 ? null : string.Format(CultureInfo.CurrentCulture, Formats.SettingsCachesLeft, left.Count);
            Summary = Describe();
        });
    }

    /// <summary>How much is kept, and where.</summary>
    public string Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the last clear could not delete; null when it deleted everything.</summary>
    public string? Left
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Clear { get; }

    private string Describe() => string.Format(CultureInfo.CurrentCulture, Formats.SettingsCachesSummary, CacheFolder.Size(_root) / 1e6, _root);
}
