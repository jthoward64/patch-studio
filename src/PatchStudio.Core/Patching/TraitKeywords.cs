// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>A Trait's keywords on a record: those it adds, and those the record carries while it has the Trait.</summary>
internal static class TraitKeywords
{
    /// <returns>The keywords the Trait adds that the record carries while it has the Trait; none while it does not.</returns>
    public static IReadOnlyList<KeywordRef> Given(SessionTrait trait, EffectiveContext record) =>
        Present(trait, record) ? [.. Added(trait, record).Where(k => Carries(record, k))] : [];

    public static IEnumerable<KeywordRef> Added(SessionTrait trait, IRecordContext record) => Expanded(trait, record).Select(e => e.Change).OfType<AddKeyword>().Select(a => a.Keyword);

    public static bool Carries(EffectiveContext record, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => record.Keywords.Contains(form.FormKey),
        RuntimeKeyword runtime => record.HasKeyword(runtime.EditorId),
    };

    public static bool Present(SessionTrait trait, IRecordContext record) => Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, record);

    private static List<Edit> Expanded(SessionTrait trait, IRecordContext record) => Untrusted.Try(() => trait.Trait.Expand(record).ToList()) ?? [];
}
