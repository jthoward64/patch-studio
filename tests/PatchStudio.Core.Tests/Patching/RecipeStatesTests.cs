// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RecipeStatesTests
{
    [Fact]
    public void ListsWhatEachRecipeWouldStillApply()
    {
        var iron = FakeRecords.Armor("RecipeIron", "Iron Helmet");
        var silk = FakeRecords.Armor("RecipeSilk", "Silk Hood");
        var heavy = new FakeTrait("heavy", _ => []);
        var byName = new FakeRecipe("byName", r => r.Name!.Contains("Iron", StringComparison.Ordinal) ? ["p:heavy", "gone:trait"] : []);
        var never = new FakeRecipe("never", _ => []);
        var sessions = PatcherSessions.Open([new FakePatcher("p", [heavy], [byName, never])], null!);
        var none = ProjectReplay.Replay([], sessions, _ => null);

        var state = RecipeStates.For(sessions, none, [iron, silk]).ShouldHaveSingleItem();

        state.Recipe.QualifiedName.ShouldBe("p:byName");
        state.Records.ShouldBe([iron.FormKey]);
        state.Traits.ShouldBe(["p:heavy"]);
        var applied = ProjectReplay.Replay([new ApplyTrait("p:heavy", [iron.FormKey])], sessions, r => r == iron.FormKey ? iron : null);
        RecipeStates.For(sessions, applied, [iron, silk]).ShouldBeEmpty();
    }
}
