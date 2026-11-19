// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;

namespace PatchStudio.Tests.Support.Fakes;

/// <summary>In-memory Skyrim armors to patch.</summary>
public static class FakeRecords
{
    public static readonly SkyrimMod Mod = new(ModKey.FromFileName("Fake.esp"), SkyrimRelease.SkyrimSE);

    private static readonly Lock Writing = new();

    public static RecordContext Armor(string editorId, string name, params FormKey[] keywords)
    {
        lock (Writing)
        {
            var armor = Mod.Armors.AddNew(editorId);
            armor.Name = name;
            armor.Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(k))];
            return new RecordContext(armor, "Armor", armor.FormKey.ModKey, _ => null);
        }
    }

    /// <summary>Makes something in <see cref="Mod"/>, one test at a time, as making records draws on its shared next form ID.</summary>
    public static T Add<T>(Func<SkyrimMod, T> make)
    {
        lock (Writing)
        {
            return make(Mod);
        }
    }

    public static FormKey Keyword(string editorId)
    {
        lock (Writing)
        {
            return Mod.Keywords.AddNew(editorId).FormKey;
        }
    }
}
