// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Tests.Patching;

internal sealed class FakeTrait(string name, Func<IRecordContext, IEnumerable<Edit>> expand, string? group = null, string? category = null) : ITrait
{
    public TraitInfo Info { get; } = new(name, name, Category: category, ExclusiveGroup: group);

    public bool AppliesTo(IRecordContext record) => true;

    public IEnumerable<Edit> Expand(IRecordContext record) => expand(record);
}

internal sealed class FakeRecipe(string name, Func<IRecordContext, IEnumerable<string>> traits) : IRecipe
{
    public RecipeInfo Info { get; } = new(name, name);

    public IEnumerable<string> TraitsFor(IRecordContext record) => traits(record);
}

internal sealed class FakePatcher(
    string id,
    IReadOnlyList<ITrait> traits,
    IReadOnlyList<IRecipe>? recipes = null,
    IReadOnlyList<IRuntimeLayer>? layers = null,
    IReadOnlyList<IRecordPreview>? previews = null,
    Func<IRecordContext, IReadOnlyList<ITrait>, IEnumerable<TraitEdit>>? expand = null) : IPatcher, IPatcherSession
{
    public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

    public IEnumerable<TraitEdit> Expand(IRecordContext record, IReadOnlyList<ITrait> applied) =>
        expand?.Invoke(record, applied) ?? applied.SelectMany(t => t.Expand(record).Select(e => new TraitEdit(t, e)));

    public IReadOnlyList<ITrait> Traits => traits;

    public IReadOnlyList<IRecipe> Recipes => recipes ?? [];

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => layers ?? [];

    public IReadOnlyList<IRecordPreview> Previews => previews ?? [];

    public IPatcherSession? Open(IModlistContext modlist) => this;
}

/// <summary>In-memory Skyrim armors to patch.</summary>
internal static class FakeRecords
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

    public static FormKey Keyword(string editorId)
    {
        lock (Writing)
        {
            return Mod.Keywords.AddNew(editorId).FormKey;
        }
    }
}
