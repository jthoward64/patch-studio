// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An open project: its file, its modlist, and the records it shows.</summary>
internal sealed class ProjectViewModel : ReactiveObject, IDisposable
{
    private readonly ConcurrentDictionary<RecordKind, Lazy<Task<RecordCatalog>>> _catalogs = [];
    private readonly Task<GameData>? _data;

    public ProjectViewModel(string? path, Project project, bool readOnly, ModlistLibrary library)
    {
        Path = path;
        Project = project;
        ReadOnly = readOnly;
        var modlist = library.Find(project.ModlistId);
        ModlistName = modlist?.Name;
        Error = modlist is null ? Strings.ModlistNotFound : null;
        if (modlist?.Source.ReadGame() is { } game)
        {
            _data = Task.Run(() => GameData.Load(modlist.Open().Source));
            var kinds = RecordKinds.For(game);
            Records = new RecordListViewModel(kinds, kinds.FirstOrDefault(k => k.Name == "Armor"), ReadAsync);
        }
    }

    public Project Project { get; }

    /// <summary>Where the project was last saved; null until it is.</summary>
    public string? Path
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool ReadOnly { get; }

    public string? ModlistName { get; }

    public string? Error { get; }

    /// <summary>The record list; null when the modlist cannot be read.</summary>
    public RecordListViewModel? Records { get; }

    public void Dispose() => Records?.Dispose();

    /// <returns>The type's records, read once per project.</returns>
    private Task<RecordCatalog> ReadAsync(RecordKind kind) =>
        _catalogs.GetOrAdd(kind, k => new Lazy<Task<RecordCatalog>>(async () =>
        {
            var data = await _data!.ConfigureAwait(false);
            return await Task.Run(() => RecordCatalog.Read(data, k)).ConfigureAwait(false);
        })).Value;
}
