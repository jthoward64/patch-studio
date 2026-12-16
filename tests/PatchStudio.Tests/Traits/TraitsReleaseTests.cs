// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using Mutagen.Bethesda;
using System.Runtime.CompilerServices;
using PatchStudio.Core.Patching;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;
using static PatchStudio.Tests.Traits.ArmoryProject;

namespace PatchStudio.Tests.Traits;

/// <summary>What the Traits panel worked out for a selection is let go once another selection replaces it.</summary>
public sealed class TraitsReleaseTests
{
    [Fact]
    public Task TheTraitStatesOfASelectionReplacedByOneOfAnotherTypeAreLetGo() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight", "ArmorCuirass", "ArmorHelmet", "WeapTypeSword");
        var armory = game.Mod("Armory");
        (armory.Armors.AddNew("PlateCuirass").Name, armory.Armors.AddNew("IronHelmet").Name) = ("Plate Cuirass", "Iron Helmet");
        var sword = armory.Weapons.AddNew("IronSword");
        (sword.Name, sword.BasicStats) = ("Iron Sword", new() { Weight = 9 });
        using var project = await Opened(game).ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, Row(project, "Plate Cuirass"), Row(project, "Iron Helmet"));
        await Ui.Until(() => States(project.Traits!).Count > 0, "the armors' Traits", () => $"{States(project.Traits!).Count} states, {project.Traits!.Layouts.Count} layouts, summary {project.Traits.Summary}").ConfigureAwait(true);
        var armors = Weakly(project.Traits!);

        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => records.Rows.Select(r => r.Name).SequenceEqual(["Iron Sword"]), "the sword listed").ConfigureAwait(true);
        ProjectSetup.Select(project, Row(project, "Iron Sword"));
        await Ui.Until(() => Weight(project.Traits!).Text == "9", "the sword's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);
        var swords = States(project.Traits!).Keys.ToHashSet(StringComparer.Ordinal);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        List<string> armorOnly = [.. armors.Keys.Where(k => !swords.Contains(k))];
        armorOnly.ShouldNotBeEmpty();
        armorOnly.Where(k => armors[k].IsAlive).ShouldBeEmpty();
    });

    private static IReadOnlyDictionary<string, TraitState> States(TraitsViewModel traits) =>
        (IReadOnlyDictionary<string, TraitState>)typeof(TraitsViewModel).GetField("_states", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(traits)!;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Dictionary<string, WeakReference> Weakly(TraitsViewModel traits) => States(traits).ToDictionary(s => s.Key, s => new WeakReference(s.Value), StringComparer.Ordinal);
}
