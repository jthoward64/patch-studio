// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// One Complex Sorter plugin's rules as a run of their own type, which switches the plugin on: it suggests the Traits of the changes its rules
/// make to a record, with the plugin's own settings.
/// </summary>
/// <param name="plugin">The plugin.</param>
/// <param name="book">The rules of the data folder.</param>
internal sealed class FisPluginRecipe(CsPlugin plugin, CsRuleBook book) : IRecipe
{
    private const string Patcher = "fis";

    public RecipeInfo Info { get; } = new($"cs:{plugin.Id}", plugin.Name, plugin.Description);

    public RecipeType Type { get; } = new($"{Patcher}:cs:{plugin.Id}", plugin.Name, plugin.Description);

    public IReadOnlySet<string> RecordTypes { get; } =
        new HashSet<string>(plugin.RecordTypes.SelectMany(s => s == CsPath.AnyType ? CsRecordTypes.All : [s]).SelectMany(CsRecordTypes.Names), StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings { get; } = [.. plugin.Settings.Select(s => s.Declared).OfType<RecipeSetting>()];

    public IReadOnlySet<string> Traits { get; } = CsRuleBook.Edited(plugin).Select(e => Qualified(e.Edit.Trait)).ToHashSet(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
        ask.Running
            ? book.Actions(record, plugin, ask.Settings, ask.Modlist).DistinctBy(a => a.Trait).Where(a => !ask.Dismissed.Contains(Qualified(a.Trait)))
                .Select(a => new Suggestion(Qualified(a.Trait), Strings.FormatReasonComplexSorter(a.File)))
            : [];

    private static string Qualified(string trait) => $"{Patcher}:{trait}";
}
