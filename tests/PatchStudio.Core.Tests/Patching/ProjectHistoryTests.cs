// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectHistoryTests
{
    private static readonly Project Opened = Project.New("P", null);

    [Fact]
    public void UndoAndRedoStepBetweenTheProjectsAndANewStepDropsTheRedos()
    {
        var (a, b, c) = (Opened with { Name = "a" }, Opened with { Name = "b" }, Opened with { Name = "c" });
        var history = new ProjectHistory(Opened);

        history.CanUndo.ShouldBeFalse();
        history.Do(a);
        history.Do(b);
        history.Undo();
        history.Current.SameAs(a).ShouldBeTrue();
        history.CanRedo.ShouldBeTrue();
        history.Redo();
        history.Current.SameAs(b).ShouldBeTrue();
        history.Undo();
        history.Do(c);

        history.Current.SameAs(c).ShouldBeTrue();
        history.CanRedo.ShouldBeFalse();
        history.Undo();
        history.Undo();
        history.Current.SameAs(Opened).ShouldBeTrue();
        history.CanUndo.ShouldBeFalse();
    }

    [Fact]
    public void DoingTheSameProjectAgainIsNoStepAndAMarkPutsEverythingBack()
    {
        var history = new ProjectHistory(Opened);
        history.Do(Opened);
        history.CanUndo.ShouldBeFalse();
        history.Do(Opened with { Name = "a" });
        var mark = history.Marked();

        history.Undo();
        history.Do(Opened with { Name = "b" });
        history.Restore(mark);

        history.Current.Name.ShouldBe("a");
        history.CanRedo.ShouldBeFalse();
        history.Undo();
        history.Current.SameAs(Opened).ShouldBeTrue();
    }

    [Fact]
    public void RenamingNamesEveryStepSoUndoAndRedoKeepTheName()
    {
        var history = new ProjectHistory(Opened);
        history.Do(Opened with { LowerRange = false });
        history.Do(Opened with { LowerRange = true });
        history.Undo();

        history.Rename("Armory");

        history.Current.Name.ShouldBe("Armory");
        history.Undo();
        (history.Current.Name, history.Current.LowerRange).ShouldBe(("Armory", Opened.LowerRange));
        history.Redo();
        history.Redo();
        (history.Current.Name, history.Current.LowerRange).ShouldBe(("Armory", true));
    }

    [Fact]
    public void TheActiveLayerIsNoStepUndoAndRedoLeaveItAndOneGoneGivesWayToTheOneBelowIt()
    {
        static Project With(params string[] ids) => new("P", null, [.. ids.Select(i => new RulesLayer(i, i, EspWriter.Id))], [.. ids.Select(i => new LayerItem(i))]);
        var history = new ProjectHistory(With("a", "b"));
        history.ActiveLayer.ShouldBe("b");

        history.Activate("a");
        history.Activate("gone");

        (history.ActiveLayer, history.CanUndo).ShouldBe(("a", false));
        history.Do(With("a", "b", "c"));
        history.ActiveLayer.ShouldBe("a");
        history.Activate("c");
        var mark = history.Marked();
        history.Undo();
        history.ActiveLayer.ShouldBe("b");
        history.Redo();
        history.ActiveLayer.ShouldBe("b");
        history.Restore(mark);
        history.ActiveLayer.ShouldBe("c");
        history.Do(With());
        history.ActiveLayer.ShouldBeNull();
        history.Undo();
        history.ActiveLayer.ShouldBe("c");
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    public void UndoAndRedoGiveBackExactlyTheProjectsEachStepLeftWhateverTheStepsChanged(uint seed)
    {
        var random = new Lcg(seed);
        var mod = ModKey.FromFileName("Armory.esp");
        Rule Rule() => Contract.Rules.Rule.For(new Edit(new FormKey(mod, (uint)(0x800 + random.Next(40))), new SetName("n" + random.Next(1000))));
        var history = new ProjectHistory(Opened);
        // the project after each step done, the opened one first
        List<Project> done = [Opened];
        var at = 0;
        for (var n = 0; n < 300; n++)
        {
            var current = history.Current;
            switch (random.Next(10))
            {
                case 0 when history.CanUndo:
                    history.Undo();
                    at--;
                    break;
                case 1 when history.CanRedo:
                    history.Redo();
                    at++;
                    break;
                default:
                    var next = Step(current);
                    history.Do(next);
                    done.RemoveRange(at + 1, done.Count - at - 1);
                    done.Add(next);
                    at++;
                    break;
            }
            history.Current.SameAs(done[at]).ShouldBeTrue($"seed {seed} step {n}");
            history.Current.Layers.Select(l => l.Id).ShouldBe(done[at].Layers.Select(l => l.Id), $"seed {seed} step {n}");
        }

        Project Step(Project project)
        {
            var layer = project.Layers[random.Next(project.Layers.Count)];
            var rules = layer.Rules;
            return random.Next(8) switch
            {
                0 when rules.Count > 0 => LayerEdits.Apply(project, layer.Id, [new RemoveRule(rules[random.Next(rules.Count)])]),
                1 when rules.Count > 0 => LayerEdits.Apply(project, layer.Id, [new ReplaceRule(rules[random.Next(rules.Count)], [Rule(), Rule()])]),
                2 => LayerEdits.Apply(project, layer.Id, [new SetFlag((FlagKind)random.Next(3), [new FormKey(mod, (uint)(0x800 + random.Next(40)))])]),
                3 => project with
                {
                    Layers = [.. project.Layers, new RulesLayer("l" + project.Layers.Count + "x" + random.Next(1000), "New", EspWriter.Id, [Rule()], [])],
                },
                4 when project.Layers.Count > 1 => project with { Layers = [.. project.Layers.Where(l => l != layer)] },
                5 => project with { Layers = [.. project.Layers.Select(l => l == layer ? l with { Name = "r" + random.Next(1000) } : l)] },
                6 => project with { Layers = [.. project.Layers.Reverse()] },
                _ => LayerEdits.Apply(project, layer.Id, [new AddRule(Rule()), new CreateRecord("Location", new FormKey(mod, (uint)(0x900 + random.Next(40))), "PS_" + random.Next(1000))]),
            };
        }
    }

    [Fact]
    public void PastTheLimitTheOldestStepIsDroppedAndUndoStopsAtTheOldestKept()
    {
        var history = new ProjectHistory(Opened, limit: 3);
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            history.Do(history.Current with { Name = name });
        }

        history.Undo();
        history.Undo();
        history.Undo();

        history.Current.Name.ShouldBe("b");
        history.CanUndo.ShouldBeFalse();
        history.Redo();
        history.Redo();
        history.Redo();
        history.Current.Name.ShouldBe("e");
    }
}
