// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <param name="Keyword">The tag's name, written <c>[Keyword]</c> before an item's name.</param>
/// <param name="Group">The first tag group that lists it, translated.</param>
internal sealed record FisTag(string Keyword, string? Group)
{
    public string Text => $"[{Keyword}]";
}
