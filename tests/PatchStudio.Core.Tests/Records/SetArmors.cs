// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;

namespace PatchStudio.Core.Tests.Records;

/// <summary>Skyrim armors written as mods of a profile, for grouping into sets.</summary>
internal static class SetArmors
{
    /// <summary>A playable armor of the slots, its one addon drawn from the model.</summary>
    public static Armor Piece(SkyrimMod mod, string editorId, string name, string model, params int[] slots)
    {
        var flags = (BipedObjectFlag)slots.Aggregate(0u, (all, slot) => all | (1u << (slot - 30)));
        var addon = mod.ArmorAddons.AddNew(editorId + "AA");
        addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = flags };
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Model?>(new Model { File = model }, new Model { File = model });
        var armor = mod.Armors.AddNew(editorId);
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = flags };
        armor.Armature.Add(addon.ToLink());
        return armor;
    }

    /// <summary>The records of the plugins, each written in a mod named after it, in load order.</summary>
    public static TakenOutfit Outfit(string editorId, params Armor[] pieces) => new(editorId, [.. pieces.Select(p => TakenRole.Of(p.FormKey))]);

    public static RecordResolver Load(TempTree tree, params SkyrimMod[] plugins) => new(Data(tree, plugins), RecordKinds.For(GameRelease.SkyrimSE));

    /// <summary>The profile of the plugins, each written in a mod named after it, in load order.</summary>
    public static GameData Data(TempTree tree, params SkyrimMod[] plugins)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        foreach (var plugin in plugins)
        {
            var name = plugin.ModKey.Name;
            tree.Dir($"{mods}/{name}");
            plugin.WriteToBinary(tree.Path($"{mods}/{name}/{plugin.ModKey.FileName}"));
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", string.Concat(plugins.Select(p => $"*{p.ModKey.FileName}\n")));
        return GameData.Load(TestAmethyst.Profile(tree, string.Concat(plugins.Reverse().Select(p => $"+{p.ModKey.Name}\n"))));
    }
}
