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

    /// <returns>Whether the record carries a keyword the Trait adds that is not among those given again after the project's Edits.</returns>
    /// <param name="trait">The Trait, which the record has.</param>
    /// <param name="record">The record as runtime frameworks and the project's Edits leave it.</param>
    /// <param name="again">The Edits runtime frameworks make after the project's.</param>
    public static bool Removable(SessionTrait trait, IRecordContext record, IEnumerable<AppliedEdit> again) =>
        Added(trait, record).Where(k => Carries(record, k)).ToHashSet() is { Count: > 0 } carried
        && !carried.IsSubsetOf(again.Select(e => e.Edit.Change).OfType<AddKeyword>().Select(a => a.Keyword));

    public static IEnumerable<KeywordRef> Added(SessionTrait trait, IRecordContext record) => Expanded(trait, record).Select(e => e.Change).OfType<AddKeyword>().Select(a => a.Keyword);

    public static bool Carries(IRecordContext record, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => record.Keywords.Contains(form.FormKey),
        RuntimeKeyword runtime => record.HasKeyword(runtime.EditorId),
    };

    public static bool Present(SessionTrait trait, IRecordContext record) => Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, record);

    private static List<Edit> Expanded(SessionTrait trait, IRecordContext record) => Untrusted.Try(() => trait.Trait.Expand(record).ToList()) ?? [];
}
