// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>Ties other mods' recipes to CCOR's toggles by its global variables, as CCOR's own recipes are.</summary>
/// <param name="modlist">The load order.</param>
/// <param name="skipped">The game's own plugins and CCOR's, whose recipes are left as they are.</param>
internal sealed class CcorRecipe(IModlistContext modlist, IReadOnlySet<ModKey> skipped) : IRecipe
{
    private static readonly HashSet<string> Forges = new(["CraftingSmithingForge", "CraftingSmithingSkyforge", "DLC1LD_CraftingForgeAetherium", "DLC1CraftingDawnguard"], StringComparer.OrdinalIgnoreCase);

    private readonly CcorGlobals _globals = new(modlist);

    public RecipeInfo Info { get; } = new("ccor", Strings.RecipeName, Strings.RecipeDescription);

    public RecipeType Type { get; } = new("ccorcompatibility:ccor", Strings.RecipeName, Strings.RecipeDescription);

    public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string>(["ConstructibleObject"], StringComparer.Ordinal);

    public IReadOnlySet<string> Traits { get; } = new HashSet<string>(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

    // nothing without CCOR's globals; a bench is matched in any case, the game's own Skyforge keyword differing from the script's spelling
    public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(ask);
        if (!ask.Running || skipped.Contains(record.Plugin) || _globals.Of("CCO_MODSupported") is null
            || record.Link(RecordLink.WorkbenchKeyword) is not { } bench || modlist.KeywordEditorId(bench) is not { } benchName)
        {
            return [];
        }
        var item = new CcorItem(record.Link(RecordLink.CreatedObject) is { } made ? Made(made) : null);
        var pass = new CcorPass(record, _globals);
        if (Forges.Contains(benchName))
        {
            CcorBenches.Forge(item, pass, benchName.Equals("CraftingSmithingSkyforge", StringComparison.OrdinalIgnoreCase));
        }
        else if (benchName.Equals("CraftingSmelter", StringComparison.OrdinalIgnoreCase))
        {
            CcorBenches.Smelter(item, pass);
        }
        else if (benchName.Equals("CraftingTanningRack", StringComparison.OrdinalIgnoreCase))
        {
            CcorBenches.TanningRack(item, pass);
        }
        return [.. pass.Changes.Select(c => new Edit(record.FormKey, c))];
    }

    private IRecordContext? Made(FormKey item) =>
        CraftingRecipes.ItemTypes.FirstOrDefault(t => modlist.IsRecordType(item, t) == true) is { } type ? modlist.Record(item, type) : null;
}
