// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What an earlier run that ended left.</summary>
/// <param name="State">What it said of its files.</param>
/// <param name="Find">Where a file it made is, by its data-relative path; null for none. Called on many threads at once.</param>
public sealed record PrevisBefore(IReadOnlyList<byte> State, Func<string, string?> Find)
{
    public static PrevisBefore None { get; } = new([], _ => null);
}
