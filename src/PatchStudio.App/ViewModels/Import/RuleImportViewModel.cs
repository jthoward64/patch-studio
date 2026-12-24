// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using DynamicData;
using PatchStudio.Contract;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Picks a framework's installed rule files, or files picked from disk, whole, and takes their rules into the project.</summary>
internal sealed class RuleImportViewModel : ImportDialogViewModel, IDisposable
{
    private static readonly IComparer<RuleFileRowViewModel> ByModThenPath = Comparer<RuleFileRowViewModel>.Create((a, b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a.Mod, b.Mod) is var mod and not 0 ? mod : StringComparer.OrdinalIgnoreCase.Compare(a.Path, b.Path));

    private readonly CancellationTokenSource _closed = new();
    private readonly SourceList<RuleFileRowViewModel> _rows = new();
    private readonly IDisposable _binding;
    private readonly ProjectSession _session;
    private readonly PatcherManifest _patcher;
    private readonly RuleFilePlaces? _places;
    private readonly ObservableAsPropertyHelper<string?> _empty;
    private readonly CompositeDisposable _ticks;
    private bool _following;

    /// <param name="session">The project.</param>
    /// <param name="patcher">The patcher whose files these are.</param>
    /// <param name="files">Its installed rule files, read from <see cref="ProjectSession.RuleFiles"/>.</param>
    /// <param name="generate">Puts what the files give into new generated layers as one undo step.</param>
    public RuleImportViewModel(ProjectSession session, PatcherManifest patcher, IReadOnlyList<RuleFile> files, Func<IReadOnlyList<GeneratedStep>, Task> generate)
    {
        (_session, _patcher, _places) = (session, patcher, session.RuleFilePlaces(patcher.Id));
        Title = Formats.Format(Formats.RuleImportTitle, patcher.Name);
        var rows = _rows.Connect();
        _binding = rows
            .Sort(ByModThenPath)
            .Bind(out var bound)
            .Subscribe();
        Files = bound;
        _empty = _rows.CountChanged.Select(c => c == 0 ? Formats.Format(Formats.RuleImportNone, patcher.Name) : null).ToProperty(this, v => v.Empty);
        var added = files.Select(f => new RuleFileRowViewModel(f)).ToList();
        _rows.AddRange(added);
        Counted = CountAsync(added);
        _ticks = new CompositeDisposable(
            rows.AutoRefresh(r => r.Picked).ToCollection().Subscribe(_ => this.RaisePropertyChanged(nameof(AllPicked))),
            rows.WhenPropertyChanged(r => r.Picked, notifyOnInitialValue: false).Subscribe(c => Follow(c.Sender)));
        var picked = rows.AutoRefresh(r => r.Picked).ToCollection().Select(c => c.Any(r => r.Picked)).StartWith(false);
        Imports(async () =>
        {
            var files = Files.Where(f => f.Picked).Select(f => f.File).ToList();
            await generate(await Task.Run(() => session.ImportSteps(files)).ConfigureAwait(true)).ConfigureAwait(true);
            Result = ImportText.WithUnmatched(Formats.Format(Formats.RuleImportDone, files.Sum(f => f.Rules.Count), files.Count), files.Sum(f => f.Unmatched));
            foreach (var row in Files.Where(f => f.Picked).ToList())
            {
                row.Picked = false;
            }
        }, picked);
        AddFiles = ReactiveCommand.CreateFromTask(AddFilesAsync, Observable.Return(CanAddFiles));
        AddFiles.ThrownExceptions.Subscribe(Failed);
        ToggleSelected = ReactiveCommand.Create(() =>
        {
            if (Selection.FirstOrDefault(r => r.CanPick) is { } first)
            {
                first.Picked = !first.Picked;
            }
        });
    }

    /// <summary>
    /// Whether every file that can be taken in is ticked, none is, or some are (null); setting it ticks or unticks every one.
    /// </summary>
    public bool? AllPicked
    {
        get => Files.Where(f => f.CanPick).ToList() switch
        {
            { Count: 0 } => false,
            var pickable when pickable.All(f => f.Picked) => true,
            var pickable when pickable.All(f => !f.Picked) => false,
            _ => null,
        };
        set
        {
            if (value is { } picked)
            {
                Tick(Files, picked);
            }
        }
    }

    /// <summary>The rows selected; ticking or unticking one of them does the same to the rest.</summary>
    public IReadOnlyList<RuleFileRowViewModel> Selection { get; set; } = [];

    /// <summary>Flips the first selected file that can be taken in, the rest of the selection following it.</summary>
    public ReactiveCommand<Unit, Unit> ToggleSelected { get; }

    /// <summary>Says the framework has no files to take in; null when it has some.</summary>
    public string? Empty => _empty.Value;

    public string Title { get; }

    /// <summary>The framework's files the project has not taken in and the files picked, by mod.</summary>
    public ReadOnlyObservableCollection<RuleFileRowViewModel> Files { get; }

    /// <summary>Finishes once every installed file's Edits are counted, or the dialog has closed.</summary>
    public Task Counted { get; }

    /// <summary>Whether the framework reads files a user could pick from disk.</summary>
    public bool CanAddFiles => _places is not null;

    /// <summary>Picks rule files from disk, puts each where the framework reads it, asking for a folder where neither its path nor its name says, and lists them.</summary>
    public ReactiveCommand<Unit, Unit> AddFiles { get; }

    /// <summary>Asks for rule files on disk; empty when none is picked.</summary>
    public Interaction<string, IReadOnlyList<string>> PickFiles { get; } = new();

    /// <summary>Asks which folder each file goes in; null to add none of them.</summary>
    public Interaction<RuleFoldersViewModel, IReadOnlyDictionary<string, string>?> ChooseFolders { get; } = new();

    /// <summary>Stops counting the files' Edits.</summary>
    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
        _ticks.Dispose();
        _binding.Dispose();
        _empty.Dispose();
        _rows.Dispose();
    }

    private async Task AddFilesAsync()
    {
        var places = _places!;
        var picked = await PickFiles.Handle(Formats.Format(Formats.RuleImportAddTitle, _patcher.Name)).ConfigureAwait(true);
        if (picked.Count == 0)
        {
            return;
        }
        var placed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var unplaced = new List<string>();
        foreach (var file in picked)
        {
            if (RuleFilePlacing.Place(file, places) is { } path)
            {
                placed.TryAdd(path, file);
            }
            else
            {
                unplaced.Add(file);
            }
        }
        List<RuleFileRowViewModel> notes = [];
        if (unplaced.Count > 0 && places.Folders.Count > 0)
        {
            if (await ChooseFolders.Handle(new RuleFoldersViewModel(_patcher.Name, unplaced, places.Folders)).ConfigureAwait(true) is not { } folders)
            {
                return;
            }
            foreach (var (file, folder) in folders)
            {
                placed.TryAdd($"{folder}/{Path.GetFileName(file)}", file);
            }
        }
        else
        {
            notes.AddRange(unplaced.Select(f => Noted(Path.GetFileName(f), f, Formats.Format(Formats.RuleImportUnplaced, _patcher.Name))));
        }
        var read = await Task.Run(() => _session.RuleFilesPicked(_patcher.Id, placed)).ConfigureAwait(true);
        notes.AddRange(placed.Where(p => !read.Any(f => string.Equals(f.Path, p.Key, StringComparison.OrdinalIgnoreCase)))
            .Select(p => Noted(p.Key, p.Value, Formats.Format(Formats.RuleImportReadsNothing, _patcher.Name))));
        var added = read.Select(f => new RuleFileRowViewModel(f) { Picked = true }).Concat(notes).ToList();
        _rows.Edit(list =>
        {
            list.RemoveMany([.. list.Where(r => added.Any(a => string.Equals(a.Path, r.Path, StringComparison.OrdinalIgnoreCase)))]);
            list.AddRange(added);
        });
        await CountAsync(added).ConfigureAwait(true);
    }

    // a selected row ticked or unticked by hand sets the rest of the selection the same
    private void Follow(RuleFileRowViewModel row)
    {
        if (!_following && Selection.Contains(row))
        {
            Tick(Selection, row.Picked);
        }
    }

    private void Tick(IEnumerable<RuleFileRowViewModel> rows, bool picked)
    {
        _following = true;
        try
        {
            foreach (var row in rows.ToList())
            {
                row.Picked = picked;
            }
        }
        finally
        {
            _following = false;
        }
    }

    private RuleFileRowViewModel Noted(string path, string file, string note) => new(new RuleFile(_patcher.Name, path, Path.GetFileName(Path.GetDirectoryName(file)), [], null), note);

    // a file that cannot be counted is left blank and the rest are still counted
    private async Task CountAsync(IReadOnlyList<RuleFileRowViewModel> rows)
    {
        var closed = _closed.Token;
        foreach (var row in rows.Order(ByModThenPath))
        {
            var counted = Task.Run(() => _session.EditsOf(row.File), CancellationToken.None);
            await Task.WhenAny(counted).ConfigureAwait(true);
            if (closed.IsCancellationRequested)
            {
                return;
            }
            if (counted.Exception is null)
            {
                row.Edits = (await counted.ConfigureAwait(true)).ToString(CultureInfo.CurrentCulture);
            }
        }
    }
}
