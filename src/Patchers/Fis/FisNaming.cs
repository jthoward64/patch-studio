// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>Writes an item's FIS tags: the applied ones, and the name's own where a slot has none applied.</summary>
/// <remarks>
/// An item with an instance naming rule takes its tags through the rule, as FIS Sorter and Complex Sorter write them: a keyword per
/// tag and slot on the item, and an entry for that keyword in a rule set placed before the rule's own.
/// </remarks>
internal static class FisNaming
{
    /// <summary>
    /// The name's tags replaced by <c>[first] [second]</c>. An unapplied first slot keeps the name's first tag; an
    /// unapplied second keeps the name's second only while the first is unapplied too.
    /// </summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="config">FIS as installed.</param>
    /// <param name="names">Reads the tags a naming rule gives.</param>
    /// <param name="first">The Trait applied to the first slot.</param>
    /// <param name="second">The Trait applied to the second slot.</param>
    public static IEnumerable<TraitEdit> Write(IRecordContext record, FisConfig config, FisInstanceNames names, FisSlotTrait? first, FisSlotTrait? second)
    {
        var owner = (ITrait?)first ?? second;
        if (owner is null || record.Name is not { } name)
        {
            yield break;
        }
        var parsed = config.Parse(name);
        var firstTag = first?.Keyword ?? parsed.First;
        var secondTag = second?.Keyword ?? (first is null ? parsed.Second : null);
        var rule = record.Link(RecordLink.InstanceNamingRule);
        string[] prefixes = [.. new[] { firstTag, secondTag }.OfType<string>().Select(t => $"[{t}]")];
        // the name already reads as the tags would leave it
        var kept = rule is null && NameTags.Compose(parsed.Rest, prefixes, []) == name;
        if (parsed.Rest != name && !kept)
        {
            yield return new TraitEdit(owner, new Edit(record.FormKey, new SetName(parsed.Rest)));
        }
        if (string.Join(' ', prefixes) is { Length: > 0 } tags)
        {
            foreach (var template in Templates(record).Where(t => t == name || t == parsed.Rest).Distinct())
            {
                yield return new TraitEdit(owner, new Edit(record.FormKey, new RenameObjectTemplates(template, $"{tags} {parsed.Rest}")));
            }
        }
        if (rule is { } naming)
        {
            foreach (var edit in Rule(record, naming, names, firstTag, false, (ITrait?)first ?? owner).Concat(Rule(record, naming, names, secondTag, true, (ITrait?)second ?? owner)))
            {
                yield return edit;
            }
            yield break;
        }
        if (kept)
        {
            yield break;
        }
        if (firstTag is not null)
        {
            yield return new TraitEdit(owner, new Edit(record.FormKey, new AddNameTag(NameTagPosition.Prefix, $"[{firstTag}]")));
        }
        if (secondTag is not null)
        {
            yield return new TraitEdit((ITrait?)second ?? owner, new Edit(record.FormKey, new AddNameTag(NameTagPosition.Prefix, $"[{secondTag}]")));
        }
    }

    // a template named like the item names the instances made from it, unique weapons among them
    private static IEnumerable<string> Templates(IRecordContext record) => (record.Record switch
    {
        IWeaponGetter weapon => weapon.ObjectTemplates?.Select(t => t.Name?.String),
        IArmorGetter armor => armor.ObjectTemplates?.Select(t => t.Name?.String),
        _ => null,
    } ?? []).OfType<string>();

    // the slot's keyword on the item in place of another tag's, and the rule's entry for it; a slot given no tag is left as it is
    private static IEnumerable<TraitEdit> Rule(IRecordContext record, Mutagen.Bethesda.Plugins.FormKey rule, FisInstanceNames names, string? tag, bool second, ITrait owner)
    {
        if (tag is null)
        {
            yield break;
        }
        var keyword = FisKeywords.For(tag, second);
        foreach (var (form, _) in names.SlotKeywords(record, second).Where(k => k.EditorId != keyword))
        {
            yield return new TraitEdit(owner, new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(form))));
        }
        yield return new TraitEdit(owner, new Edit(record.FormKey, new AddKeyword(new RuntimeKeyword(keyword))));
        yield return new TraitEdit(owner, new Edit(rule, new AddNamingRuleEntry(second ? 1 : 0, $"[{tag}]", [new RuntimeKeyword(keyword)])));
    }
}
