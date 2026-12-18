// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Tests.Traits;

/// <summary>Two armors and a weapon; a's Armor marks type marks any armor it is run on, and its Weapon marks type is for weapons only.</summary>
internal sealed class RecipeRunFixture
{
    private ConcurrentQueue<FormKey> _asked = new();

    private RecipeRunFixture(FormKey plain, FormKey other, FormKey blade, FormKey marked)
    {
        (Plain, Other, Blade) = (plain, other, blade);
        Patcher = new FakePatcher("a", [new FakeKeywordTrait("marked", marked, group: "M")],
        [
            new FakeRecipe("armor", r =>
            {
                _asked.Enqueue(r.FormKey);
                return ["a:marked"];
            }, new HashSet<string> { "a:marked" }, runOnly: true, type: new RecipeType("a:armor", "Armor marks"), recordTypes: new HashSet<string> { "Armor" }),
            new FakeRecipe("weapons", _ => ["a:marked"], new HashSet<string> { "a:marked" }, runOnly: true, type: new RecipeType("a:weapons", "Weapon marks"),
                recordTypes: new HashSet<string> { "Weapon" }),
        ]);
    }

    public FormKey Plain { get; }

    public FormKey Other { get; }

    public FormKey Blade { get; }

    public FakePatcher Patcher { get; }

    /// <summary>The records the armor Recipe was asked about while run since this was last called, each once.</summary>
    public IReadOnlyList<FormKey> TakeAsked() => [.. Interlocked.Exchange(ref _asked, new ConcurrentQueue<FormKey>()).Distinct()];

    public static RecipeRunFixture Add(SkyrimMo2 game)
    {
        var armory = game.Mod("Armory");
        var marked = armory.Keywords.AddNew("Marked");
        var plain = armory.Armors.AddNew("Plain");
        plain.Name = "Plain";
        var other = armory.Armors.AddNew("Other");
        other.Name = "Other";
        var blade = armory.Weapons.AddNew("Blade");
        blade.Name = "Blade";
        return new RecipeRunFixture(plain.FormKey, other.FormKey, blade.FormKey, marked.FormKey);
    }

    /// <summary>The game's project open with the fixture's patcher, once its armors are listed.</summary>
    public async Task<ProjectViewModel> Opened(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: [Patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
