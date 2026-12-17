// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using PatchStudio.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Asks for a program that was not found: downloaded, or one the user has.</summary>
internal sealed class ToolProgramViewModel : ReactiveObject, IDisposable
{
    private readonly CancellationTokenSource _closed = new();

    /// <param name="name">The program's name.</param>
    /// <param name="pick">The title of the dialog that picks the file that starts it.</param>
    /// <param name="file">The name that file has; null for any.</param>
    /// <param name="page">Where its authors offer it.</param>
    /// <param name="download">The version to download; null when there is none for this system.</param>
    /// <param name="downloads">Downloads it.</param>
    public ToolProgramViewModel(string name, string pick, string? file, Uri page, ToolDownload? download, ToolDownloads downloads)
    {
        (Pick, File, Page) = (pick, file, page);
        Title = Formats.Format(Formats.ToolGetTitle, name);
        Intro = Formats.Format(download is null ? Formats.ToolGetIntroPage : Formats.ToolGetIntro, name);
        Detail = download is null ? null : Formats.Format(Formats.ToolGetDetail, download.Name, download.Version, download.Size / 1e6, download.File.Host);
        Download = ReactiveCommand.CreateFromTask(async () =>
        {
            (Problem, Share) = (null, 0);
            try
            {
                Program = await Task.Run(() => downloads.GetAsync(download!, new Progress<double>(s => Share = s), _closed.Token)).ConfigureAwait(true);
            }
            catch (OperationCanceledException) when (_closed.IsCancellationRequested)
            {
            }
            catch (InvalidDataException)
            {
                Problem = Strings.ToolGetChanged;
            }
            catch (Exception failed) when (failed is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                Problem = Punctuation.Labeled(Strings.ToolGetFailed, failed.Message);
            }
        });
        HasDownload = download is not null;
        IsDownloading = Download.IsExecuting;
        IsIdle = Download.IsExecuting.Select(d => !d);
    }

    public string Title { get; }

    public string Intro { get; }

    /// <summary>The version that can be downloaded, its size and from where; null when there is none.</summary>
    public string? Detail { get; }

    /// <summary>The title of the dialog that picks the file that starts it.</summary>
    public string Pick { get; }

    /// <summary>The name that file has; null for any.</summary>
    public string? File { get; }

    /// <summary>Where its authors offer it.</summary>
    public Uri Page { get; }

    public bool HasDownload { get; }

    public ReactiveCommand<Unit, Unit> Download { get; }

    public IObservable<bool> IsDownloading { get; }

    public IObservable<bool> IsIdle { get; }

    /// <summary>How much of it is here, from 0 to 1.</summary>
    public double Share
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the download gave nothing; null when nothing went wrong.</summary>
    public string? Problem
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The file that starts it, once there is one.</summary>
    public string? Program
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Stops a download that still runs.</summary>
    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
    }
}
