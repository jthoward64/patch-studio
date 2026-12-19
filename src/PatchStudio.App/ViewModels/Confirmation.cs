// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels;

/// <summary>A question going on or not.</summary>
/// <param name="Title">The window's title.</param>
/// <param name="Text">What going on does.</param>
/// <param name="Confirm">The button that goes on, with its access key.</param>
internal sealed record Confirmation(string Title, string Text, string Confirm)
{
    /// <summary>The button going on another way, with its access key; null for none.</summary>
    public string? Other { get; init; }

    public bool HasOther => Other is not null;
}
