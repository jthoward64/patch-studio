// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisHolotapeTests
{
    private const string PackFile = "Complex Sorter/Plugins/FIS2.ini";

    private const string Pack = """
        [Plugin]
        id = fis2
        activeDefault = true
        useTagSet = FIS
        [Rules.NOTE]
        EDID contains Voice = holotape_voice
        * = holotape_custom_mod
        [Rules.ARMO]
        * = settings_armor
        [TagSet.FIS]
        holotape_voice = [Settings]
        holotape_custom_mod = [Settings]
        settings_armor = [Settings]
        """;

    private static readonly RuleSource ModRule = new(PackFile, 7);

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void TheHolotapeRuleIsOffByDefaultBesidePatchStudiosOwnRules()
    {
        var recipe = BuiltPatchers.Open("fis", Modlist()).Recipes.Single();

        recipe.Settings.OfType<ToggleSetting>().Select(s => (s.Id, s.Label, s.Default)).ShouldBe(
        [
            ("own-rules", "Use PatchStudio's own rules", true),
            ("lore-holotapes", "Tag mod holotapes without settings as lore", false),
        ]);
    }

    [Fact]
    public void ALoreTapeIsRetaggedLoreByTheHolotapeRuleAndStaysSettingsWithTheRuleOff()
    {
        var log = Tape("Gear_PatrolLog", "Patrol Log", Terminal("Gear_PatrolTerm", body: true));
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(log), Ask(modlist, on: true)).ShouldBe([new Suggestion("fis:HolotapeT", "PatchStudio's holotape rule: no settings found")]);
        recipe.Suggest(modlist.Context(log), Ask(modlist, on: false)).ShouldBe(
            [new Suggestion("fis:Settings", "Complex Sorter rule holotape_custom_mod in [Rules.NOTE]", Rule: ModRule)]);
    }

    [Fact]
    public void ATapeStaysSettingsWhenItsTerminalIsEmptyOrMissingItHasAMenuOrItsNameOrEditorIdHasAConfigWord()
    {
        var menu = Terminal("Gear_MenuTerm", body: true);
        menu.MenuItems = [Item(TerminalMenuItem.Types.SubmenuForceRedraw), Item(TerminalMenuItem.Types.SubmenuForceRedraw)];
        var nested = Terminal("Gear_NestedTerm", body: true);
        var inner = Terminal("Gear_InnerTerm", body: true);
        inner.MenuItems = [Item(TerminalMenuItem.Types.SubmenuReturnToTopLevel)];
        nested.MenuItems = [Item(TerminalMenuItem.Types.SubmenuTerminal, inner), Item(TerminalMenuItem.Types.DisplayText)];
        var text = Terminal("Gear_TextTerm", body: true);
        text.MenuItems = [Item(TerminalMenuItem.Types.DisplayText), Item(TerminalMenuItem.Types.DisplayImage), Item(TerminalMenuItem.Types.SubmenuForceRedraw)];
        var settings = new[]
        {
            Tape("Gear_Empty", "Empty", Terminal("Gear_EmptyTerm", body: false)),
            Tape("Gear_Missing", "Missing", null),
            Tape("Gear_Menu", "Menu", menu),
            Tape("Gear_Nested", "Nested", nested),
            Tape("Gear_Tape", "Mod Configuration", Terminal("Gear_ConfTerm", body: true)),
            Tape("Gear_DebugTape", "Tape", Terminal("Gear_DebugTerm", body: true)),
            Tape("Gear_Cheats", "Cheater's Tape", Terminal("Gear_CheatTerm", body: true)),
            Tape("Gear_SettlementCommand", "Command", Terminal("Gear_CommandTerm", body: true)),
            Tape("Gear_Options", "Options and SETTINGS", Terminal("Gear_OptionsTerm", body: true)),
            Tape("Gear_Guide", "-= Mod Help =-", Terminal("Gear_HelpTerm", body: true)),
            Tape("Gear_FigurineTrackerHolotape", "Holotape: Figurines", Terminal("Gear_TrackerTerm", body: true)),
        };
        var lore = Tape("Gear_Texts", "Texts", text);
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        settings.Select(t => recipe.Suggest(modlist.Context(t), Ask(modlist, on: true)).Single().Trait).ShouldAllBe(t => t == "fis:Settings");
        recipe.Suggest(modlist.Context(lore), Ask(modlist, on: true)).Single().Trait.ShouldBe("fis:HolotapeT");
    }

    [Fact]
    public void OnlyTheModHolotapeRulesSettingsIsRetagged()
    {
        var voice = Tape("Gear_VoiceLog", "Voice Log", Terminal("Gear_VoiceTerm", body: true));
        var armor = _mod.Armors.AddNew("Gear_Shirt");
        armor.Name = "Shirt";
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(voice), Ask(modlist, on: true)).Single().Trait.ShouldBe("fis:Settings");
        recipe.Suggest(modlist.Context(armor), Ask(modlist, on: true)).Single().Trait.ShouldBe("fis:Settings");
    }

    [Fact]
    public void WithoutALoreTagInTheTagSetTheTapeStaysSettings()
    {
        var log = Tape("Gear_PatrolLog", "Patrol Log", Terminal("Gear_PatrolTerm", body: true));
        var modlist = Modlist(["Settings"]);
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(log), Ask(modlist, on: true)).Single().Trait.ShouldBe("fis:Settings");
    }

    [Fact]
    public void ATapeAlreadyTaggedSettingsIsRetaggedLoreWhenARunReplacesTheTag()
    {
        var log = Tape("Gear_PatrolLog", "[Settings] Patrol Log", Terminal("Gear_PatrolTerm", body: true));
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(log), Ask(modlist, on: true) with { Replacing = new HashSet<string> { "fis:Settings" } }).Select(s => s.Trait).ShouldBe(["fis:HolotapeT"]);
    }

    private static RecipeAsk Ask(TestModlist modlist, bool on) => RecipeAsks.Run(modlist) with { Settings = new Dictionary<string, object> { ["lore-holotapes"] = on } };

    private Holotape Tape(string editorId, string name, Terminal? terminal)
    {
        var tape = _mod.Holotapes.AddNew(editorId);
        tape.Name = name;
        tape.Data = new HolotapeTerminal { Terminal = terminal is null ? new FormLinkNullable<ITerminalGetter>(_mod.GetNextFormKey()) : terminal.ToNullableLink() };
        return tape;
    }

    private Terminal Terminal(string editorId, bool body)
    {
        var terminal = _mod.Terminals.AddNew(editorId);
        if (body)
        {
            terminal.BodyTexts = [new TerminalBodyText { Text = "Day one." }];
        }
        return terminal;
    }

    private static TerminalMenuItem Item(TerminalMenuItem.Types type, Terminal? submenu = null) =>
        new() { Type = type, ItemText = "Item", Submenu = submenu is null ? new FormLinkNullable<ITerminalGetter>() : submenu.ToNullableLink() };

    private TestModlist Modlist(string[]? defined = null)
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files[PackFile] = Pack;
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            $"""<TagConfiguration><tags iconLibraryFile="Lib.swf">{string.Concat((defined ?? ["Settings", "HolotapeT"]).Select(t => $"""<tag keyword="{t}" icon="I.{t}" />"""))}</tags></TagConfiguration>""";
        return modlist;
    }
}
