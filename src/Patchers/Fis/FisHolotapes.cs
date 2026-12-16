// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// PatchStudio's holotape rule: a mod's holotape Complex Sorter tags Settings holds settings when its terminal is empty, it offers a menu,
/// or its name or editor ID has a configuration word; otherwise it is lore.
/// </summary>
internal static class FisHolotapes
{
    /// <summary>The ident FIS2's rule gives every mod's holotape.</summary>
    public const string ModIdent = "holotape_custom_mod";

    public const string Settings = "Settings";

    public const string Lore = "HolotapeT";

    private static readonly string[] ConfigWords = ["config", "setting", "debug", "cheat", "settlement", "help", "tracker"];

    // items that open, return from or redraw a terminal, across the terminal and its submenus
    private const int MenuItems = 2;

    /// <summary>Whether the holotape holds settings rather than lore.</summary>
    /// <param name="record">The holotape.</param>
    /// <param name="seen">The modlist its terminal is read through.</param>
    /// <param name="name">Its name without the tags it shows.</param>
    public static bool HoldsSettings(IRecordContext record, IModlistContext seen, string? name) =>
        record.Record is not IHolotapeGetter tape
        || Worded(name) || Worded(record.EditorId)
        || tape.Data is not IHolotapeTerminalGetter terminal
        || seen.Record(terminal.Terminal.FormKey, "Terminal")?.Record is not ITerminalGetter top
        || ((top.BodyTexts?.Count ?? 0) == 0 && (top.MenuItems?.Count ?? 0) == 0)
        || Choices(top, seen, []) >= MenuItems;

    private static bool Worded(string? text) => text is not null && ConfigWords.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));

    private static int Choices(ITerminalGetter terminal, IModlistContext seen, HashSet<FormKey> walked)
    {
        if (!walked.Add(terminal.FormKey))
        {
            return 0;
        }
        var count = 0;
        foreach (var item in terminal.MenuItems ?? [])
        {
            if (item.Type is not (TerminalMenuItem.Types.DisplayText or TerminalMenuItem.Types.DisplayImage))
            {
                count++;
            }
            if (item.Submenu.FormKeyNullable is { IsNull: false } submenu && seen.Record(submenu, "Terminal")?.Record is ITerminalGetter next)
            {
                count += Choices(next, seen, walked);
            }
        }
        return count;
    }
}
