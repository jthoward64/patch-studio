// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The list keys a rule line adds and removes keywords with.</summary>
/// <param name="Add">The key listing keywords added.</param>
/// <param name="Remove">The key listing keywords removed.</param>
/// <param name="AddEntry">How a keyword added is written in its list, the keyword's form reference as <c>{0}</c>.</param>
public sealed record KeywordKeys(string Add = "keywordsToAdd", string Remove = "keywordsToRemove", string AddEntry = "{0}")
{
    public static KeywordKeys Default { get; } = new();
}
