// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A field the user sets by hand on the selected records, showing what they hold.</summary>
/// <param name="label">What it is.</param>
/// <param name="commit">Sets the text on the records, null taking back what was set by hand; false when none took it; throws to keep text it refuses for correcting.</param>
internal sealed class RecordFieldViewModel(string label, Func<string?, Task<bool>> commit) : TypedField<string>(label)
{
    private string? _shown;
    // whether the records were shown since setting began, which may not hold the text as typed
    private bool _shownSince;

    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    // spaces around what the records hold are theirs, not typed
    /// <inheritdoc />
    public override bool HasTyped => Text != (_shown ?? "") && Typed != (_shown ?? "");

    protected override string Typed => Text.Trim();

    /// <param name="applies">Whether any selected record has it.</param>
    /// <param name="shown">The value they all hold; null when they differ or hold none.</param>
    /// <param name="mixed">Whether they differ.</param>
    public void Show(bool applies, string? shown, bool mixed)
    {
        // what the user is typing stays until it is set
        if (!HasTyped)
        {
            Text = shown ?? "";
        }
        (_shown, _shownSince, Applies, Mixed) = (shown, true, applies, mixed);
    }

    protected override Task<bool> SetAsync(string typed)
    {
        _shownSince = false;
        return commit(typed.Length == 0 ? null : typed);
    }

    protected override void Hold(string typed) => _shown = _shownSince ? _shown : typed;

    protected override void ShowHeld() => Text = _shown ?? "";
}
