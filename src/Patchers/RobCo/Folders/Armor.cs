// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_armors.cpp: one scan; named records are one more filter group, so exclusions apply to them.</summary>
internal sealed class Armor : RobCoFolder
{
    private static readonly string[] Positive = ["filterByArmors", "filterByKeywords", "filterByKeywordsOr", "filterByBipedSlots", "filterByBipedSlotsOr"];

    public override string Name => "armor";

    public override string Switch => "iEnableArmorPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Armor"];

    public override string Filter => "filterByArmors";

    public override bool AbortsReading(RobCoText text) => BadNumbers(text, "changeDamageTypes", FormNumbers) || BadNumbers(text, "changeDamageTypesByMult", FormNumbers);

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        var positive = new[]
        {
            line.Listed(Filter) ? line.Named(Filter) : null,
            SlotGroup(text),
            line.KeywordGroup("filterByKeywords", "filterByKeywordsOr"),
        };
        var everything = !Positive.Any(line.Listed);
        var excluded = new RuleFilter[]
        {
            line.AnyKeyword("filterByKeywordsExcluded"),
            new AnyOf([.. line.Slots("filterByBipedSlotsExcluded").Select(s => new HasBipedSlot(s))]),
            line.Named("filterByArmorsExcluded"),
        };
        return One(line.Scan(RecordTypes, positive, everything, excluded),
        [
            .. line.Set("damageResist", RecordField.ArmorRating, CNumbers.Stod, (0, ushort.MaxValue)),
            .. line.Add("damageResistToAdd", RecordField.ArmorRating, CNumbers.Stod, (0, ushort.MaxValue)),
            .. line.Multiply("damageResistMult", RecordField.ArmorRating, CNumbers.Stod, (0, ushort.MaxValue)),
            .. line.UnmodelledActions("objectEffect", "health", "healthMult"),
            .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
            .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            .. line.AttachParentSlots(),
            .. line.Slots("bipedSlotsToAdd").Select(s => (Change)new AddBipedSlot(s)),
            .. line.Slots("bipedSlotsToRemove").Select(s => (Change)new RemoveBipedSlot(s)),
            .. line.UnmodelledActions("changeDamageTypes", "changeDamageTypesByMult"),
            .. line.Name(),
            .. RobCoLinks.Read(line, "instanceNamingRule", RecordLink.InstanceNamingRule, nullIgnoresCase: true),
        ]);
    }

    // an entry naming no slot makes the AND list fail (object_armors.cpp:125-150)
    private static AllOf? SlotGroup(RobCoText text)
    {
        var all = text.List("filterByBipedSlots");
        var any = text.List("filterByBipedSlotsOr");
        if (all.Count == 0 && any.Count == 0)
        {
            return null;
        }
        List<RuleFilter> parts = [];
        if (all.Count > 0)
        {
            var slots = all.Select(RuleSlots.Read).ToList();
            parts.Add(slots.Any(s => s is null) ? new AnyOf([]) : new AllOf([.. slots.Select(s => new HasBipedSlot(s!.Value))]));
        }
        if (any.Count > 0)
        {
            parts.Add(new AnyOf([.. any.Select(RuleSlots.Read).OfType<int>().Select(s => new HasBipedSlot(s))]));
        }
        return new AllOf(parts);
    }
}
