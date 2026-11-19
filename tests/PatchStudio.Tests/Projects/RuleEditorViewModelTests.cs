// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Tests.Projects;

public sealed class RuleEditorViewModelTests
{
    [Fact]
    public Task ACountThatFailsSaysWhyAndTheNextChangeIsCountedAgain() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var counts = 0;
        using var editor = await RuleEditorViewModel.OpenAsync(
            SkyrimMo2.Open(modlist, new Project(modlist.Id, [])), "Armor", null,
            _ => ++counts == 1 ? throw new InvalidOperationException("the count failed") : 7).ConfigureAwait(true);

        editor.Add.Chips.Adding = editor.Add.Chips.Choices.Single(c => c.Label == "ArmorHeavy");
        await Ui.Until(() => editor.Said == "the count failed", "the failed count to say why", () => $"{editor.Said}").ConfigureAwait(true);
        editor.NameContains = "plate";

        await Ui.Until(() => editor.Said == Formats.Format(Formats.RuleEditorMatches, 7), "the next count", () => $"{editor.Said}").ConfigureAwait(true);
    });
}
