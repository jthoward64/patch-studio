// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A field the user sets by hand on the selected records, showing what they hold.</summary>
internal sealed class RecordFieldViewModel : ReactiveObject, ISkippable
{
    private readonly Func<string?, Task<bool>> _commit;
    private string? _shown;

    /// <param name="label">What it is.</param>
    /// <param name="commit">Sets the text on the records, null taking back what was set by hand; false when none took it; throws to keep text it refuses for correcting.</param>
    public RecordFieldViewModel(string label, Func<string?, Task<bool>> commit)
    {
        (Label, _commit) = (label, commit);
        Commit = ReactiveCommand.CreateFromTask(CommitAsync);
    }

    public string Label { get; }

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record has it.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the records hold different values.</summary>
    public bool Mixed
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Placeholder));
        }
    }

    public string? Placeholder => Mixed ? Strings.TraitsMixed : null;

    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Sets what the user typed, if it differs from what the records hold.</summary>
    public ReactiveCommand<Unit, Unit> Commit { get; }

    /// <param name="applies">Whether any selected record has it.</param>
    /// <param name="shown">The value they all hold; null when they differ or hold none.</param>
    /// <param name="mixed">Whether they differ.</param>
    public void Show(bool applies, string? shown, bool mixed)
    {
        // what the user is typing stays until it is set
        if (Text == (_shown ?? ""))
        {
            Text = shown ?? "";
        }
        (_shown, Applies, Mixed) = (shown, applies, mixed);
    }

    private async Task CommitAsync()
    {
        var text = Text.Trim();
        if (text == (_shown ?? ""))
        {
            return;
        }
        if (await _commit(text.Length == 0 ? null : text).ConfigureAwait(true))
        {
            _shown = Text;
        }
        else
        {
            Text = _shown ?? "";
        }
    }
}
