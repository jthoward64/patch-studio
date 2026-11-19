// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>What every import dialog has: its import, whether it runs, what it came to, and closing.</summary>
internal abstract class ImportDialogViewModel : ReactiveObject
{
    /// <summary>Whether the import runs.</summary>
    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the last import brought in, or why it failed.</summary>
    public string? Result
    {
        get;
        protected set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Import { get; private set; } = null!;

    public ReactiveCommand<Unit, Unit> Close { get; } = ReactiveCommand.Create(() => { });

    /// <summary>Makes <see cref="Import"/>; each dialog calls it once, from its constructor.</summary>
    /// <param name="import">The import's work.</param>
    /// <param name="canImport">Whether there is anything to import; always when null.</param>
    protected void Imports(Func<Task> import, IObservable<bool>? canImport = null)
    {
        Import = ReactiveCommand.CreateFromTask(import, canImport);
        Import.IsExecuting.Subscribe(on => Working = on);
        Import.ThrownExceptions.Subscribe(Failed);
    }

    /// <summary>Says why the import failed.</summary>
    protected virtual void Failed(Exception error) => Result = ProblemText.Of(error);
}
