// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Support;

public static class EffectiveWith
{
    /// <summary>The record as Edits leave it carrying exactly these keywords.</summary>
    public static EffectiveContext Keywords(IRecordContext record, IModlistContext modlist, IEnumerable<KeywordRef> keywords)
    {
        var effective = new EffectiveContext(record, modlist);
        foreach (var keyword in record.Keywords)
        {
            effective.Apply(new RemoveKeyword(new KeywordForm(keyword)));
        }
        foreach (var keyword in keywords)
        {
            effective.Apply(new AddKeyword(keyword));
        }
        return effective;
    }
}
