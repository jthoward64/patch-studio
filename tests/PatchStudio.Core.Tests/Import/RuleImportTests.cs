// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class RuleImportTests
{
    private static readonly RuleFilter Armor = new RecordTypeIs("Armor");
    private static readonly RuleFilter Nothing = new AnyOf([]);
    private static readonly RuleFilter Everything = new AllOf([]);

    [Fact]
    public void RulesNoRecordCanMatchAreLeftOutOfTheirFileAndCountedAndAFileOfOnlySuchRulesIsStillSwitchedOffWhole()
    {
        var layer = new Layer(
            Line("live.ini", 1, Armor),
            Line("live.ini", 2, Nothing),
            Line("live.ini", 3, new AllOf([Armor, Nothing])),
            Line("live.ini", 4, new AnyOf([Nothing, new AllOf([Nothing])])),
            Line("live.ini", 5, new Negated(Everything)),
            Line("live.ini", 6, new Negated(new AnyOf([Armor, Everything]))),
            Line("live.ini", 7, new AnyOf([Armor, Nothing])),
            Line("live.ini", 8, new Negated(Nothing)),
            Line("dead.ini", 1, Nothing));

        var files = RuleImport.Files([layer], _ => "Mod", new HashSet<string>());

        var live = files.Single(f => f.Path == "live.ini");
        live.Rules.Select(r => r.Source!.Line).ShouldBe([1, 7, 8]);
        live.Unmatched.ShouldBe(5);
        var dead = files.Single(f => f.Path == "dead.ini");
        dead.Rules.ShouldBeEmpty();
        dead.Unmatched.ShouldBe(1);
        var actions = RuleImport.Actions(files);
        actions.OfType<AddRule>().Select(a => a.Rule.Source!.Line).ShouldBe([1, 7, 8]);
        actions.OfType<IgnoreRuleFiles>().ShouldHaveSingleItem().Files.ShouldBe(["live.ini", "dead.ini"], ignoreOrder: true);
    }

    private static Rule Line(string path, int line, RuleFilter filter) => new(filter, [new HasTrait("vanilla:ArmorLight")], new RuleSource(path, line));

    private sealed class Layer(params Rule[] rules) : IRuntimeLayer
    {
        public RuntimeLayerInfo Info => new("layer", new HashSet<Type> { typeof(HasTrait) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "layer.dll"));

        public IReadOnlyList<string> Problems => [];

        public IReadOnlyList<Rule> Rules => rules;

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => [];
    }
}
