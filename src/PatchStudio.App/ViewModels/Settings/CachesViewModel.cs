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
    private readonly Func<string, long> _size;
    // only the measure asked for last is shown, as one begun before a clear can end after the one that follows it
    private int _measures;

    /// <param name="root">The cache folder.</param>
    /// <param name="forgetOpen">Makes the open project forget what it keeps, so it writes none of it back.</param>
    /// <param name="size">Measures the folder, off the calling thread; <see cref="CacheFolder.Size"/> when null.</param>
    public CachesViewModel(string root, Action forgetOpen, Func<string, long>? size = null)
    {
        (_root, _size) = (root, size ?? CacheFolder.Size);
        Measured = MeasureAsync();
        Clear = ReactiveCommand.CreateFromTask(async () =>
        {
            forgetOpen();
            var left = await Task.Run(() => CacheFolder.Clear(root)).ConfigureAwait(true);
            Left = left.Count == 0 ? null : string.Format(CultureInfo.CurrentCulture, Formats.SettingsCachesLeft, left.Count);
            await MeasureAsync().ConfigureAwait(true);
        });
        Clear.ThrownExceptions.Subscribe(e => Left = ProblemText.Of(e));
    }

    /// <summary>How much is kept, and where; empty until the folder is measured, or when it cannot be.</summary>
    public string Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Ends once the folder as it was found is measured.</summary>
    public Task Measured { get; }

    /// <summary>What the last clear could not delete, or why it failed; null when it deleted everything.</summary>
    public string? Left
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Clear { get; }

    private async Task MeasureAsync()
    {
        var asked = ++_measures;
        try
        {
            var size = await Task.Run(() => _size(_root)).ConfigureAwait(true);
            if (asked != _measures)
            {
                return;
            }
            Summary = string.Format(CultureInfo.CurrentCulture, Formats.SettingsCachesSummary, size / 1e6, _root);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Summary = asked == _measures ? "" : Summary;
        }
    }
}
