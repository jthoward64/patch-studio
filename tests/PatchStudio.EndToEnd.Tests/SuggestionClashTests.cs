// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The built Recipes never suggest two Traits of one exclusive group for the same record.</summary>
public sealed class SuggestionClashTests
{
    private static readonly (string Shape, ArmorType Type, BipedObjectFlag Slot)[] Shapes =
    [
        ("heavy cuirass", ArmorType.HeavyArmor, BipedObjectFlag.Body),
        ("light cuirass", ArmorType.LightArmor, BipedObjectFlag.Body),
        ("clothes", ArmorType.Clothing, BipedObjectFlag.Body),
        ("shoes", ArmorType.Clothing, BipedObjectFlag.Feet),
    ];

    [Fact]
    public void NoNameRuleInAnyShapeOfArmorLeadsToAClash()
    {
        using var game = new SkyrimMo2();
        OutfitFrameworks.LoadAll(game);
        var mod = game.Mod("Armory");
        var armors = new Dictionary<Mutagen.Bethesda.Plugins.FormKey, string>();
        foreach (var word in NameWords())
        {
            foreach (var (shape, type, slot) in Shapes)
            {
                var armor = mod.Armors.AddNew();
                armor.Name = $"Plain {word}";
                armor.ArmorRating = 50;
                armor.BodyTemplate = new BodyTemplate { ArmorType = type, FirstPersonFlags = slot };
                armors[armor.FormKey] = $"\"{armor.Name}\" as {shape}";
            }
        }
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        var suggested = SuggestionStates.For(session.Patchers, session.Replay, [.. armors.Keys.Select(a => ListedRecord.Of(session, a))], session.Modlist,
            TestContext.Current.CancellationToken);

        suggested.SelectMany(s => s.Records).Distinct().Count().ShouldBe(armors.Count);
        suggested.Where(s => s.Clash is not null)
            .SelectMany(s => s.Records.Select(r => $"{armors[r]}: {s.Trait.QualifiedName} against {s.Clash}"))
            .Order(StringComparer.Ordinal).ShouldBeEmpty();
    }

    // each name rule's first English word
    private static List<string> NameWords()
    {
        using var catalog = OutfitFrameworks.Catalog();
        return
        [
            .. catalog.RootElement.GetProperty("name_rules").EnumerateArray()
                .Select(r => r.GetProperty("words").EnumerateArray().Select(w => w.GetString()!).FirstOrDefault(w => w.All(char.IsAscii)))
                .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }
}
