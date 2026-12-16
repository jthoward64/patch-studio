// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>A Complex Sorter plugin a hand-written Recipe type runs, with the type's own settings standing in for the plugin's.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Book">The rules of the data folder.</param>
internal sealed record FisClaim(CsPlugin Plugin, CsRuleBook Book)
{
    private const string Patcher = "fis";

    // the masters Complex Sorter's own plugins name as the game's in SPECIAL:MasterESP
    private static readonly HashSet<string> GameMasters =
        [with(StringComparer.OrdinalIgnoreCase), "Fallout4", "DLCRobot", "DLCworkshop01", "DLCCoast", "DLCworkshop02", "DLCworkshop03", "DLCNukaWorld"];

    /// <summary>The plugins of the data folder, by ID, that hand-written types run; the generic plugin types leave them out.</summary>
    public static IReadOnlySet<string> Claimed { get; } = new HashSet<string>(
        [FisEcoRecipe.Eco, FisMoveRecipesRecipe.Awkcr, FisAnimationsRecipe.Iaf, FisAnimationsRecipe.Angel], StringComparer.OrdinalIgnoreCase);

    /// <summary>The value of one of the plugin's toggles as the user left it in Complex Sorter, else the plugin's default.</summary>
    public bool Toggle(string name) => Plugin.Settings.FirstOrDefault(s => s.Id == Id(name)) is { Default: "true" };

    /// <summary>Whether the plugin declares the setting.</summary>
    public bool Declares(string name) => Plugin.Settings.Any(s => s.Id == Id(name));

    /// <summary>The Traits of the changes the plugin's rules make to a record, qualified, with the file of each rule.</summary>
    /// <param name="record">The record.</param>
    /// <param name="seen">The modlist the record's links are read through, as <see cref="RecipeAsk.Modlist"/>.</param>
    /// <param name="values">The plugin's settings by name; one left out keeps the value the user gave it in Complex Sorter.</param>
    /// <param name="shown">The FIS tag the item shows, which item sorting goes on from.</param>
    public IEnumerable<(string Trait, string File)> Actions(IRecordContext record, IModlistContext seen, IEnumerable<(string Name, object Value)> values, string? shown = null) =>
        Book.Actions(record, Plugin, values.Where(v => Declares(v.Name)).ToDictionary(v => Id(v.Name), v => v.Value, StringComparer.Ordinal), seen, shown)
            .Select(a => (Qualified(a.Trait), a.File));

    /// <summary>The Traits of every change the plugin's rules for the record types make, qualified.</summary>
    public IEnumerable<string> Traits(params string[] signatures) =>
        CsRuleBook.Edited(Plugin).Where(e => signatures.Contains(e.Edit.RecordType, StringComparer.Ordinal)).Select(e => Qualified(e.Edit.Trait));

    /// <summary>Whether the record is one of the game's own, as Complex Sorter's plugins tell by its master.</summary>
    public static bool Vanilla(IRecordContext record) => GameMasters.Contains(Path.GetFileNameWithoutExtension(record.FormKey.ModKey.FileName));

    /// <summary>The suggestions of a run, each Trait once, less those dismissed.</summary>
    public static IEnumerable<Suggestion> Suggested(IEnumerable<(string Trait, string File)> actions, RecipeAsk ask) =>
        actions.DistinctBy(a => a.Trait).Where(a => !ask.Dismissed.Contains(a.Trait)).Select(a => new Suggestion(a.Trait, Strings.FormatReasonComplexSorter(a.File)));

    public static string Qualified(string trait) => $"{Patcher}:{trait}";

    private string Id(string name) => $"{Plugin.Id}:{name}";
}
