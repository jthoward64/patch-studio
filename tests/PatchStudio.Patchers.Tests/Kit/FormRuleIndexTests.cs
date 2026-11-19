// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class FormRuleIndexTests
{
    [Fact]
    public void AFolderLayerFindingRulesByFormLeavesTheSameEditsAndMatchesAsTryingEveryRule()
    {
        var mod = new SkyrimMod(ModKey.FromFileName("Gear.esp"), SkyrimRelease.SkyrimSE);
        var first = new KeywordForm(mod.Keywords.AddNew("First").FormKey);
        var second = new KeywordForm(mod.Keywords.AddNew("Second").FormKey);
        var a = mod.Armors.AddNew("A");
        var b = mod.Armors.AddNew("B");
        var c = mod.Armors.AddNew("C");
        var d = mod.Armors.AddNew("D");
        var modlist = new TestModlist(GameRelease.SkyrimSE, mod);
        static RuleFilter Is(Armor armor) => new FormIs(armor.FormKey);
        var armor = new RecordTypeIs("Armor");
        RuleFilter[] filters =
        [
            new AllOf([armor, new AnyOf([Is(a), Is(b)])]),
            new HasKeyword(first),
            new AllOf([Is(c), new AnyOf([new FrameworkFilter("t", "key", "value"), new HasKeyword(second)])]),
            new AnyOf([Is(a), new HasKeyword(second)]),
            new AllOf([new AllOf([Is(a)]), new AnyOf([Is(b), Is(a)])]),
            new AnyOf([new FrameworkFilter("t", "key", "value"), new HasKeyword(first)]),
            new Negated(Is(a)),
            Is(b),
            armor,
            new AllOf([Is(a), Is(b)]),
        ];
        Change[][] changes =
        [
            [new AddKeyword(first)],
            [new AddKeyword(second)],
            [new SetName("C")],
            [new RemoveKeyword(first)],
            [new SetName("A"), new AddKeyword(first)],
            [new SetField(RecordField.Weight, 1)],
            [new SetField(RecordField.Weight, 2)],
            [new SetName("B")],
            [new SetField(RecordField.Value, 3)],
            [new SetName("Never")],
        ];
        List<Rule> rules = [.. filters.Select((f, i) => new Rule(f, changes[i], new RuleSource("armor/a.ini", i + 1)))];
        var layer = new FolderRuleLayer(
            new FrameworkIdentity("t", "T"), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "t.dll"), "", [], [(["Armor"], rules)], [], new HashSet<string>(), modlist);
        var compiled = rules.Where(r => r.Filter.CanMatch).Select(r => CompiledRule.Of(r, modlist)).ToList();

        new FormRuleIndex(compiled).For(d.FormKey).Select(r => r.Rule.Source!.Line).ShouldBe([2, 4, 6, 7, 9]);
        foreach (var record in new[] { a, b, c, d }.Select(modlist.Context))
        {
            var every = new RuleRun(record, modlist);
            foreach (var rule in compiled)
            {
                every.Apply(rule);
            }
            layer.Expand(record).ShouldBe(every.Edits());
            layer.Matches(record).ShouldBe(every.Matches, RuleMatchComparer.Instance);
        }
        layer.Matches(modlist.Context(a)).Select(m => m.Source.Line).ShouldBe([1, 2, 4, 5, 6, 9]);
        layer.Matches(modlist.Context(c)).Where(m => !m.Decided).Select(m => m.Source.Line).ShouldBe([3, 6]);
    }
}
