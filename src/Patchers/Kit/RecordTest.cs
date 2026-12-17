// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Something about the record itself a mesh shape rule needs before it measures.</summary>
/// <param name="Description">How a reason names it, such as "an armor slot without the body's".</param>
/// <param name="Holds">Whether the record has it.</param>
public sealed record RecordTest(string Description, Func<IRecordContext, bool> Holds)
{
    /// <summary>The record carries one of these keywords.</summary>
    public static RecordTest AnyKeyword(params IReadOnlyList<string> keywords) => new(string.Join(Strings.ListOr, keywords), r =>
    {
        foreach (var keyword in keywords)
        {
            if (r.HasKeyword(keyword))
            {
                return true;
            }
        }
        return false;
    });
}
