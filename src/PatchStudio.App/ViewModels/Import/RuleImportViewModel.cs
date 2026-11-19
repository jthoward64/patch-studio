// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>Picks a framework's installed rule files, whole, and takes their rules into the project.</summary>
internal sealed class RuleImportViewModel : ReactiveObject, IDisposable
{
    private readonly CancellationTokenSource _closed = new();

    /// <param name="session">The project.</param>
    /// <param name="framework">What the framework is called.</param>
    /// <param name="files">Its installed rule files, read from <see cref="ProjectSession.RuleFiles"/>.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    public RuleImportViewModel(ProjectSession session, string framework, IReadOnlyList<RuleFile> files, Func<IReadOnlyList<ProjectAction>, Task> act)
    {
        Title = Formats.Format(Formats.RuleImportTitle, framework);
        Empty = files.Count == 0 ? Formats.Format(Formats.RuleImportNone, framework) : null;
        Files = [.. files.OrderBy(f => f.Mod, StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
            .Select(f => new RuleFileRowViewModel(f))];
        Counted = CountAsync(session);
        var picked = Observable.Merge(Files.Select(r => r.WhenAnyValue(f => f.Picked))).Select(_ => Files.Any(f => f.Picked)).StartWith(false);
        Import = ReactiveCommand.CreateFromTask(async () =>
        {
            var files = Files.Where(f => f.Picked).Select(f => f.File).ToList();
            await act(await Task.Run(() => session.ImportActions(files)).ConfigureAwait(true)).ConfigureAwait(true);
            Result = Formats.Format(Formats.RuleImportDone, files.Sum(f => f.Rules.Count), files.Count);
            foreach (var row in Files.Where(f => f.Picked).ToList())
            {
                row.Picked = false;
            }
        }, picked);
        Import.IsExecuting.Subscribe(on => Working = on);
        Import.ThrownExceptions.Subscribe(e => Result = ProblemText.Of(e));
        Close = ReactiveCommand.Create(() => { });
    }

    /// <summary>Says the framework has no files to take in; null when it has some.</summary>
    public string? Empty { get; }

    public string Title { get; }

    /// <summary>The framework's files the project has not taken in, by mod.</summary>
    public IReadOnlyList<RuleFileRowViewModel> Files { get; }

    /// <summary>Finishes once every file's Edits are counted, or the dialog has closed.</summary>
    public Task Counted { get; }

    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Result
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Import { get; }

    public ReactiveCommand<Unit, Unit> Close { get; }

    /// <summary>Stops counting the files' Edits.</summary>
    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
    }

    // a file that cannot be counted is left blank and the rest are still counted
    private async Task CountAsync(ProjectSession session)
    {
        var closed = _closed.Token;
        foreach (var row in Files)
        {
            var counted = Task.Run(() => session.EditsOf(row.File), CancellationToken.None);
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
