// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class ChangeTextTests
{
    private static readonly FormKey Sword = FormKey.Factory("000800:Skyrim.esm");
    private static readonly FormKey Guild = FormKey.Factory("000801:Skyrim.esm");

    [Fact]
    public void EveryFieldLinkFlagAndListHasALabel()
    {
        static string[] Labels<T>(Func<T, string> label)
            where T : struct, Enum => [.. Enum.GetValues<T>().Select(label)];
        foreach (var labels in new[] { Labels<RecordField>(RecordLabels.Field), Labels<RecordLink>(RecordLabels.Link), Labels<RecordFlagKind>(RecordLabels.Flag), Labels<RecordList>(RecordLabels.List) })
        {
            labels.ShouldAllBe(l => !string.IsNullOrWhiteSpace(l));
        }
    }

    [Fact]
    public void WordsEveryKindOfChangeNamingFormsAndRotationsInDegrees()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            Change[] every =
            [
                new AddKeyword(new KeywordForm(Sword)), new RemoveKeyword(new RuntimeKeyword("Made")), new SetName("Blade"), new AddNameTag(NameTagPosition.Prefix, "Old"),
                new AddObjectModProperty(new ObjectModProperty("Damage", ObjectModValueType.Number, ObjectModFunction.Add, 2)),
                new RemoveObjectModProperty(new ObjectModProperty("Damage", ObjectModValueType.Number, ObjectModFunction.Add, 2)),
                new AddBipedSlot(32), new RemoveBipedSlot(33), new SetLink(RecordLink.DefaultOutfit, null), new SetField(RecordField.RotationZ, Math.PI / 2),
                new AddToField(RecordField.PositionX, 5), new MultiplyField(RecordField.Scale, 1.5), new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true),
                new AddEntry(RecordList.Factions, Guild, 2), new RemoveEntry(RecordList.Spells, Sword), new FrameworkAction("spid", "Outfit", "Rags|NONE"),
                new AddAttachParentSlot(Sword), new RemoveAttachParentSlot(Sword), new DistributeItem(Sword, 1, 2), new AddToFormList(Sword, new FormListEntry(Guild, Sword)),
                new HasTrait("sakr:Heavy", "sakr:Armor"), new NotTrait("sakr:Heavy"), new SwapObjectModPropertyForm(Sword, Guild),
                new AddEffect(Sword, 2.5f, 0, 60, First: true), new RemoveEffect(Sword), new ClearEffects(), new SetEffectValues(null, null, 10, null, 1.5f),
                new AddToEffectValues(Sword, 1, null, null),
                new RemoveItem(Sword, 5, null, 2, 2), new RemoveItem(Sword, First: true), new ClearItems(), new SetDescription("Sharp"),
                new DropObjectModProperties("Ammo"), new DropObjectModProperties(null, Sword), new AddNamingRuleEntry(0, "[Pistol]", [new RuntimeKeyword("FIS_Tag_Pistol")]),
                new RenameObjectTemplates("Unique", "[Pistol] Unique"), new ReplaceLinks(Sword, Guild), new RemoveFromFormList(Sword),
                new SetIngredient(Sword, 3), new RemoveIngredient(Sword), new AddCondition(new RecordCondition("GetGlobalValue", Sword, "GreaterThanOrEqualTo", null, Guild, Or: true), First: true),
                new RemoveCondition(new RecordCondition("GetCurrentTime", null, "LessThan", 6)), new CarryField("EnchantmentAmount"),
                new SetText(RecordText.ActivateText, "Pull"), new SetText(RecordText.ButtonText, "Yes", 2),
                new SetStatRange(NpcStat.FireResist, new StatRange(-10, 25.5, 0.7, 2)),
            ];
            typeof(Change).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Change)) && !t.IsAbstract).ShouldBe(every.Select(c => c.GetType()).Distinct(), ignoreOrder: true);
            var words = every.ToDictionary(c => c, c => ChangeText.Of(c, form => form == Sword ? "Iron Sword" : "Guild"));

            words.Values.ShouldAllBe(w => !string.IsNullOrWhiteSpace(w));
            words[every[0]].ShouldBe("Add keyword Iron Sword");
            words[every[1]].ShouldBe("Remove keyword Made");
            words[every[8]].ShouldBe($"Outfit: {Strings.EditLinkNone}");
            words[every[9]].ShouldBe("Rotation Z: 90°");
            words[every[12]].ShouldBe("Starts disabled: on".Replace("Starts disabled", Strings.FlagInitiallyDisabled, StringComparison.Ordinal));
            words[every[13]].ShouldBe("Add to Factions: Guild at rank 2");
            words[every[15]].ShouldBe("Outfit: Rags|NONE (not simulated)");
            words[every[18]].ShouldBe("Give 2 × Iron Sword");
            words[new RemoveItem(Sword, 5, null, 2, 2)].ShouldBe("Take out Iron Sword (Level at least 5, Count is 2)");
            words[new RemoveItem(Sword, First: true)].ShouldBe("Take out Iron Sword (first entry)");
            words[new ClearItems()].ShouldBe($"Entries: {Strings.EditLinkNone}");
            ChangeText.Of(new DistributeItem(Sword, 3, 1, Once: true, ChanceNone: 25), _ => "Iron Sword").ShouldBe("Give if missing 1 × Iron Sword from level 3, 25% chance of none");
            words[new SwapObjectModPropertyForm(Sword, Guild)].ShouldBe("Swap property form Iron Sword → Guild");
            words[new ReplaceLinks(Sword, Guild)].ShouldBe("Replace links Iron Sword → Guild");
            words[new RemoveFromFormList(Sword)].ShouldBe("Take out Iron Sword");
            words[new SetIngredient(Sword, 3)].ShouldBe("Recipe takes 3 × Iron Sword");
            words[new RemoveIngredient(Sword)].ShouldBe("Remove recipe item Iron Sword");
            words[new AddCondition(new RecordCondition("GetGlobalValue", Sword, "GreaterThanOrEqualTo", null, Guild, Or: true), First: true)]
                .ShouldBe("Add condition first GetGlobalValue(Iron Sword) >= Guild OR");
            words[new RemoveCondition(new RecordCondition("GetCurrentTime", null, "LessThan", 6))].ShouldBe("Remove condition GetCurrentTime() < 6");
            words[new AddEffect(Sword, 2.5f, 0, 60, First: true)].ShouldBe("Add effect Iron Sword first: magnitude 2.5, area 0, duration 60");
            words[new RemoveEffect(Sword)].ShouldBe("Remove effect Iron Sword");
            words[new SetDescription("Sharp")].ShouldBe("Description: Sharp");
            words[new SetStatRange(NpcStat.FireResist, new StatRange(-10, 25.5, 0.7, 2))].ShouldBe("Fire resistance: -10 to 25.5, bias 0.7, multiplied by 2");
            ChangeText.Of(new SetStatRange(NpcStat.Scale, new StatRange(1, 1, Enabled: false)), _ => "").ShouldBe("Scale: not rolled");
            words[new SetText(RecordText.ActivateText, "Pull")].ShouldBe("Activation text: Pull");
            words[new SetText(RecordText.ButtonText, "Yes", 2)].ShouldBe("Button 2 text: Yes");
            words[new CarryField("EnchantmentAmount")].ShouldBe("Carry field EnchantmentAmount");
            words[new DropObjectModProperties("Ammo")].ShouldBe("Remove properties Ammo");
            words[new DropObjectModProperties(null, Sword)].ShouldBe("Remove properties Iron Sword");
            words[new ClearEffects()].ShouldBe("Remove every effect");
            ChangeText.Of(new AddNamingRuleEntry(1, "[Ranged]", []), _ => "").ShouldBe("Add naming entry [Ranged] (all items, added rule set 2)");
            ChangeText.Of(new AddNamingRuleEntry(0, "[Sniper]", [new RuntimeKeyword("A"), new RuntimeKeyword("B")]), _ => "").ShouldBe("Add naming entry [Sniper] (items with A, B, added rule set 1)");
            words[new RenameObjectTemplates("Unique", "[Pistol] Unique")].ShouldBe("Object templates named Unique: [Pistol] Unique");
            words[new AddNamingRuleEntry(0, "[Pistol]", [new RuntimeKeyword("FIS_Tag_Pistol")])].ShouldBe("Add naming entry [Pistol] (items with FIS_Tag_Pistol, added rule set 1)");
            words[new SetEffectValues(null, null, 10, null, 1.5f)].ShouldBe("First effect: area 10, magnitude × 1.5");
            words[new AddToEffectValues(Sword, 1, null, null)].ShouldBe("Add to effect Iron Sword: magnitude 1");
            words[new HasTrait("sakr:Heavy", "sakr:Armor")].ShouldBe($"{Strings.ChangeApplyTrait} sakr:Heavy");
            ChangeText.Of(new NotTrait("sakr:Heavy"), _ => "", trait => trait == "sakr:Heavy" ? "Heavy" : trait).ShouldBe($"{Strings.ChangeRemoveTrait} Heavy");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
