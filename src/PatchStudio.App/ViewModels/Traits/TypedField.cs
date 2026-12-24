// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A field the user types in, which holds what was typed until it is set on the records shown.</summary>
internal interface ITypedField
{
    /// <summary>Whether what is typed differs from what the records hold.</summary>
    bool HasTyped { get; }

    /// <summary>Sets what is typed on the records shown when it is called; fails when it is refused.</summary>
    Task SetTypedAsync();

    /// <summary>Drops what is typed, and leaves the field alone once anything still being set is.</summary>
    void Forget();
}

/// <inheritdoc cref="ITypedField" />
/// <typeparam name="T">What is typed.</typeparam>
internal abstract class TypedField<T> : HandEditField, ITypedField
    where T : notnull
{
    private (T Typed, Task Done)? _setting;
    // how many times it was made to forget, so a value set on records shown before is not taken for theirs
    private int _forgotten;

    /// <param name="label">What it is.</param>
    protected TypedField(string label)
        : base(label) => Commit = ReactiveCommand.CreateFromTask(CommitAsync);

    /// <summary>Sets what the user typed, if it differs from what the records hold.</summary>
    public ReactiveCommand<Unit, Unit> Commit { get; }

    /// <inheritdoc />
    public abstract bool HasTyped { get; }

    protected abstract T Typed { get; }

    /// <inheritdoc />
    public Task SetTypedAsync() => Commit.Execute().ToTask();

    /// <inheritdoc />
    public void Forget()
    {
        _forgotten++;
        _setting = null;
        ShowHeld();
    }

    /// <returns>False when no record took it.</returns>
    /// <exception cref="FormatException">It is refused, and stays for correcting.</exception>
    protected abstract Task<bool> SetAsync(T typed);

    /// <summary>Takes what was typed as what the records hold.</summary>
    protected abstract void Hold(T typed);

    /// <summary>Shows what the records hold in place of what is typed.</summary>
    protected abstract void ShowHeld();

    private Task CommitAsync()
    {
        if (!HasTyped)
        {
            return Task.CompletedTask;
        }
        var typed = Typed;
        if (_setting is { Done.IsCompleted: false } setting && setting.Typed.Equals(typed))
        {
            return setting.Done;
        }
        var done = SetThenShowAsync(typed);
        _setting = (typed, done);
        return done;
    }

    private async Task SetThenShowAsync(T typed)
    {
        var forgotten = _forgotten;
        var taken = await SetAsync(typed).ConfigureAwait(true);
        if (forgotten != _forgotten)
        {
            return;
        }
        var unchanged = Typed.Equals(typed);
        if (taken)
        {
            Hold(typed);
        }
        if (unchanged)
        {
            ShowHeld();
        }
    }
}
