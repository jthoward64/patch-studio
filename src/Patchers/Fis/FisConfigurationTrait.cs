// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Gives every item a naming rule names a FIS tag by its configuration, as the Complex Sorter rules mods ship tag it: entries
/// for keyword combinations attached mods add, in the first added rule set after hand-picked tags.
/// </summary>
/// <remarks>A rule no section covers takes the section for guns or melee weapons, by the animation type of a weapon it names, as Complex Sorter does.</remarks>
internal sealed class FisConfigurationTrait(Lazy<CsRuleBook?> book, IModlistContext modlist, FisWeaponAnimations animations) : ITrait
{
    public const string TraitName = "configuration";

    // after hand-picked tags, whose entries have order 0
    private const int Order = 1;

    private static readonly HashSet<string> Guns = ["Bow", "Gun", "Staff"];
    private static readonly HashSet<string> Melee = ["HandToHandMelee", "OneHandAxe", "OneHandDagger", "OneHandMace", "OneHandSword", "TwoHandAxe", "TwoHandSword"];

    public TraitInfo Info { get; } = new(TraitName, Strings.ConfigurationName, Strings.ConfigurationDescription, "FIS", null, null, "FIS");

    public bool AppliesTo(IRecordContext record) => Entries(record) is { Count: > 0 };

    public IReadOnlySet<string>? RecordTypes { get; } = new HashSet<string>(["InstanceNamingRules"], StringComparer.Ordinal);

    /// <summary>Whether the rule already has the entries, in a run in one of its rule sets.</summary>
    public bool IsPresent(IRecordContext record)
    {
        if (Entries(record) is not { Count: > 0 } entries || record.Record is not IInstanceNamingRulesGetter rules)
        {
            return false;
        }
        var wanted = entries.Select(e => Key(e.Text, e.Keywords.OfType<KeywordForm>().Select(k => k.FormKey))).ToList();
        return rules.RuleSets.Any(set =>
        {
            var held = (set.Names ?? []).Select(n => Key(n.Name?.String ?? "", (n.Keywords ?? []).Select(k => k.FormKey))).ToList();
            return Enumerable.Range(0, Math.Max(0, held.Count - wanted.Count + 1)).Any(i => held.Skip(i).Take(wanted.Count).SequenceEqual(wanted));
        });
    }

    public IEnumerable<Edit> Expand(IRecordContext record) =>
        (Entries(record) ?? []).Select(e => new Edit(record.FormKey, new AddNamingRuleEntry(0, e.Text, e.Keywords, Order)));

    /// <summary>The rule's entries whose keywords the load order has, in order; null for a rule no section covers.</summary>
    public IReadOnlyList<(string Text, IReadOnlyList<KeywordRef> Keywords)>? Entries(IRecordContext record)
    {
        if (record.RecordType != "InstanceNamingRules" || book.Value is not { } rules || record.EditorId is not { } id)
        {
            return null;
        }
        var section = rules.NamingRule(id) ?? animations.Of(record.FormKey) switch
        {
            { } gun when Guns.Contains(gun) => rules.NamingRule("_custom_INNR_guns"),
            { } melee when Melee.Contains(melee) => rules.NamingRule("_custom_INNR_melee"),
            _ => null,
        };
        if (section is null)
        {
            return null;
        }
        var entries = new List<(string, IReadOnlyList<KeywordRef>)>();
        foreach (var entry in section)
        {
            var keywords = entry.Keywords.Select(modlist.FindKeyword).ToList();
            if (!keywords.Contains(null))
            {
                entries.Add((entry.Text, [.. keywords.OfType<FormKey>().Select(k => new KeywordForm(k))]));
            }
        }
        return entries;
    }

    private static string Key(string text, IEnumerable<FormKey> keywords) => text + "|" + string.Join(',', keywords);
}
