// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>A taggroup split into two lists, the first filling the first tag slot until swapped.</summary>
internal sealed record FisPair(string FirstName, IReadOnlyList<string> First, string SecondName, IReadOnlyList<string> Second)
{
    public IEnumerable<string> Tags => First.Concat(Second);
}
