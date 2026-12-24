// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kid;

public sealed class KidRuntimeLayerTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AddsKeywordsAsTheInstalledRulesDo()
    {
        var heavy = _master.Keywords.AddNew("ArmorHeavy");
        var light = _master.Keywords.AddNew("ArmorLight");
        var marker = _master.Keywords.AddNew("Marker");
        var iron = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor, light);
        var bikini = Armor("SteelBikini", "Steel Bikini", ArmorType.LightArmor);
        var leather = Armor("LeatherHelmet", "Leather Helmet", ArmorType.LightArmor, light);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = $"""
            ; comment
            Keyword = Marker|Armor|0x{iron.FormKey.ID:X}~Skyrim.esm|NONE|100
            Keyword = PS_Created|Armor|Marker
            Keyword = PS_Chained|Armor|PS_Created
            Keyword = PS_IronAndLight|Armor|ArmorLight,*iron
            Keyword = PS_Swim|Armor|*bikini
            Keyword = PS_Heavy|Armor|NONE|HEAVY
            Keyword = PS_Maybe|Armor|NONE|NONE|50
            Keyword = PS_Dead|Clothing|NONE
            ExclusiveGroup = Weights|ArmorHeavy,ArmorLight
            Keyword = ArmorHeavy|Armor|*helmet
            """;
        modlist.Files["Sub/B_KID.ini"] = "Keyword = PS_Ignored|Armor|NONE";
        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        Added(layer, modlist.Context(iron)).ShouldBe(["Marker", "PS_Created", "PS_IronAndLight", "PS_Heavy", "PS_Chained"], ignoreOrder: true);
        Added(layer, modlist.Context(bikini)).ShouldBe(["PS_Swim"]);
        layer.Expand(modlist.Context(bikini)).ShouldHaveSingleItem().Source.ShouldBe(new RuleSource("A_KID.ini", 6));
        Added(layer, modlist.Context(leather)).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
        marker.FormKey.ShouldNotBe(heavy.FormKey);
        layer.Info.Types.ShouldNotBeNull().ShouldContain("Armor");
        layer.Info.Types.ShouldNotContain("Weapon");

        IEnumerable<string> Added(IRuntimeLayer l, IRecordContext r) => l.ExpandDeclared(r).Select(e => e.Change).Cast<AddKeyword>().Select(a => a.Keyword switch
        {
            KeywordForm form => modlist.KeywordEditorId(form.FormKey)!,
            RuntimeKeyword runtime => runtime.EditorId,
            _ => "",
        });
    }

    [Fact]
    public void AfterLinesChangeARecordExpandsAsBeforeUnlessAChangedLineIsOfferedItOrFiltersOnAKeywordItGained()
    {
        var iron = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor);
        var bikini = Armor("SteelBikini", "Steel Bikini", ArmorType.LightArmor);
        var boots = Armor("LeatherBoots", "Leather Boots", ArmorType.LightArmor);
        var sword = _master.Weapons.AddNew("IronSword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        const string Lines = """
            Keyword = PS_Swim|Armor|*bikini
            Keyword = PS_Boots|Armor|*boots
            """;
        modlist.Files["A_KID.ini"] = Lines;
        var before = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        modlist.Files["A_KID.ini"] = Lines + """

            Keyword = PS_Iron|Armor|*iron
            Keyword = PS_Wet|Armor|PS_Swim
            """;
        var after = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        bool Alike(IMajorRecordGetter record)
        {
            var context = modlist.Context(record);
            var alike = after.ExpandsAsBefore(before, context, before.Outcome(context));
            if (alike)
            {
                after.Expand(context).ShouldBe(before.Expand(context));
            }
            return alike;
        }

        (Alike(iron), Alike(bikini), Alike(boots), Alike(sword)).ShouldBe((false, false, true, true));
    }

    [Fact]
    public void AKeywordAddedToAMagicEffectCountsForWhatCarriesTheEffect()
    {
        _master.Keywords.AddNew("Loaded");
        var given = _master.Keywords.AddNew("Given");
        var (heal, harm) = (_master.MagicEffects.AddNew("Heal"), _master.MagicEffects.AddNew("Harm"));
        var (potion, poison) = (_master.Ingestibles.AddNew("Potion"), _master.Ingestibles.AddNew("Poison"));
        heal.Name = "Heal";
        potion.Effects.Add(new Effect { BaseEffect = heal.ToNullableLink(), Data = new EffectData { Magnitude = 1 } });
        poison.Effects.Add(new Effect { BaseEffect = harm.ToNullableLink(), Data = new EffectData { Magnitude = 1 } });
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        const string Lines = """
            Keyword = PS_Healing|Potion|PS_Made
            Keyword = PS_Loaded|Potion|Loaded
            Keyword = PS_Given|Potion|Given
            Keyword = PS_Lucky|Potion|PS_Rolled
            """;
        modlist.Files["A_KID.ini"] = Lines;
        var before = Layer();
        modlist.Files["A_KID.ini"] = Lines + """

            Keyword = PS_Made|Magic Effect|Heal
            Keyword = Loaded|Magic Effect|Heal
            Keyword = PS_Rolled|Magic Effect|Heal|NONE|50
            """;
        var layer = Layer();
        var (healing, harming) = (modlist.Context(potion), modlist.Context(poison));

        Added(healing).ShouldBe([new RuntimeKeyword("PS_Healing"), new RuntimeKeyword("PS_Loaded"), new RuntimeKeyword("PS_Given")], ignoreOrder: true);
        Added(harming).ShouldBeEmpty();
        layer.ExpandsAsBefore(before, healing, before.Outcome(healing)).ShouldBeFalse();
        layer.Lines(healing).ShouldContain((4, 100));

        IRuntimeLayer Layer()
        {
            var opened = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
            opened.Connect(new TestRecords(modlist, heal, harm) { Edits = [new Edit(heal.FormKey, new AddKeyword(new KeywordForm(given.FormKey)))] });
            return opened;
        }
        IEnumerable<KeywordRef> Added(IRecordContext record) => layer.ExpandDeclared(record).Select(e => ((AddKeyword)e.Change).Keyword);
    }

    [Fact]
    public void AFormFilterAlsoFindsWhatIsRelatedToTheFormAndIsUndecidedWhereThatCannotBeRead()
    {
        var flames = _master.Spells.AddNew("Flames");
        var tome = _master.Books.AddNew("Tome");
        tome.Teaches = new BookSpell { Spell = flames.ToLink() };
        var orc = _master.Races.AddNew("OrcRace");
        orc.ActorEffect = [flames.ToLink<ISpellRecordGetter>()];
        var elf = _master.Races.AddNew("ElfRace");
        var heal = _master.MagicEffects.AddNew("Heal");
        var potion = _master.Ingestibles.AddNew("Potion");
        potion.Effects.Add(new Effect { BaseEffect = heal.ToNullableLink(), Data = new EffectData { Magnitude = 1 } });
        var bread = _master.Ingestibles.AddNew("Bread");
        var bolt = _master.Projectiles.AddNew("BoltProjectile");
        var arrow = _master.Ammunitions.AddNew("Arrow");
        arrow.Projectile.SetTo(bolt);
        var (hold, town, inn) = (_master.Locations.AddNew("Hold"), _master.Locations.AddNew("Town"), _master.Locations.AddNew("Inn"));
        town.ParentLocation.SetTo(hold);
        inn.ParentLocation.SetTo(town);
        var list = _master.FormLists.AddNew("List");
        list.Items.Add(heal.ToLink<ISkyrimMajorRecordGetter>());
        list.Items.Add(bread.ToLink<ISkyrimMajorRecordGetter>());
        var setting = _master.Statics.AddNew("Static");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        static string Id(IMajorRecordGetter record) => $"0x{record.FormKey.ID:X}~Skyrim.esm";
        modlist.Files["A_KID.ini"] = $"""
            Keyword = PS_Teaches|Book|{Id(flames)}
            Keyword = PS_Casts|Race|{Id(flames)}
            Keyword = PS_Heals|Potion|{Id(heal)}
            Keyword = PS_Bolt|Ammo|{Id(bolt)}
            Keyword = PS_InHold|Location|{Id(hold)}
            Keyword = PS_Listed|Potion|{Id(list)}
            Keyword = PS_Static|Potion|{Id(setting)}
            """;
        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<string> Added(IMajorRecordGetter record) =>
            layer.ExpandDeclared(modlist.Context(record)).Select(e => ((RuntimeKeyword)((AddKeyword)e.Change).Keyword).EditorId);

        Added(tome).ShouldBeEmpty();
        Added(orc).ShouldBe(["PS_Casts"]);
        Added(elf).ShouldBeEmpty();
        Added(potion).ShouldBe(["PS_Heals", "PS_Listed"], ignoreOrder: true);
        Added(bread).ShouldBe(["PS_Listed"]);
        Added(arrow).ShouldBe(["PS_Bolt"]);
        Added(hold).ShouldBe(["PS_InHold"]);
        Added(town).ShouldBe(["PS_InHold"]);
        Added(inn).ShouldBe(["PS_InHold"]);
        layer.Problems.Count.ShouldBe(2);
        layer.Problems.ShouldContain(p => p.Text.Contains("relatedForm", StringComparison.Ordinal) && p.Text.Contains("A_KID.ini:1", StringComparison.Ordinal));
        layer.Problems.ShouldContain(p => p.Kind == UnreadKind.Skipped && p.Text.Contains("A_KID.ini:7", StringComparison.Ordinal));
    }

    [Fact]
    public void AnEditorIdTheGameKnowsNamesItsFormRatherThanAText()
    {
        var orc = _master.Races.AddNew("OrcRace");
        var tusks = _master.Races.AddNew("TuskRace");
        tusks.Name = "OrcRace";
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = "Keyword = PS_Orc|Race|OrcRace";
        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(orc)).ShouldHaveSingleItem();
        layer.ExpandDeclared(modlist.Context(tusks)).ShouldBeEmpty();
    }

    [Fact]
    public void WorkingOutWhichLinesChangedFailingOnceIsWorkedOutAgainNextTime()
    {
        var heavy = _master.Keywords.AddNew("ArmorHeavy");
        var iron = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor);
        var files = new TestModlist(GameRelease.SkyrimSE, _master);
        var modlist = new FailingKeywordNames(files);
        files.Files["A_KID.ini"] = "Keyword = PS_Swim|Armor|*bikini";
        var before = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        files.Files["A_KID.ini"] = "Keyword = PS_Swim|Armor|*bikini\nKeyword = ArmorHeavy|Armor|*iron";
        var after = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        var context = files.Context(iron);
        var expanded = before.Outcome(context);

        modlist.Fails = true;
        Should.Throw<IOException>(() => after.ExpandsAsBefore(before, context, expanded));
        modlist.Fails = false;

        after.ExpandsAsBefore(before, context, expanded).ShouldBeFalse();
        heavy.FormKey.IsNull.ShouldBeFalse();
    }

    // a modlist whose keyword names fail to read while told to
    private sealed class FailingKeywordNames(IModlistContext modlist) : ForwardedModlist(modlist), IModlistContext
    {
        public bool Fails { get; set; }

        public new string? KeywordEditorId(FormKey keyword) => Fails ? throw new IOException("keyword names unreadable") : Inner.KeywordEditorId(keyword);
    }

    [Fact]
    public void ALineWhoseOnlyEntryNamesAPluginNotLoadedIsSkippedAndTheRestStillApply()
    {
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_Bad|Armor|0x800~f*#@ Doll.esp
            Keyword = PS_FromPlugin|Armor|skyrim.esm
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe([new Edit(helmet.FormKey, new AddKeyword(new RuntimeKeyword("PS_FromPlugin")))]);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldStartWith("invalid or missing filters");
    }

    [Fact]
    public void AModelEntryMatchesTheModelOfRecordsTheGameKeepsOneForAsKidSanitizesTheEntry()
    {
        var meal = _master.MiscItems.AddNew("HomeCookedMeal");
        meal.Model = new Model { File = "Clutter\\HomeCookMesh\\HomeCookedMeal01.nif" };
        var bowl = _master.MiscItems.AddNew("Bowl");
        bowl.Model = new Model { File = "Clutter\\HomeCookMesh\\Bowl01.nif" };
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_Meal|Misc Item|Data/Meshes//Clutter/HomeCookMesh/HomeCookedMeal01.NIF
            Keyword = PS_Cook|Misc Item|*homecookmesh\bowl01.nif
            Keyword = PS_Helmet|Armor|*.nif
            Keyword = PS_Lead|Misc Item|\\\\x\\meshes\\y\\Meshes\\clutter\\homecookmesh\\homecookedmeal01.nif
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(meal)).Select(e => e.Change).ShouldBe([new AddKeyword(new RuntimeKeyword("PS_Lead")), new AddKeyword(new RuntimeKeyword("PS_Meal"))], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(bowl)).Select(e => e.Change).ShouldBe([new AddKeyword(new RuntimeKeyword("PS_Cook"))]);
        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ItemAndMagicTraitsAreDecidedAsKidsTraitClassesReadThemLeavingASpellBooksSkillUndecided()
    {
        var poison = _master.Ingestibles.AddNew("Poison");
        poison.Flags = Ingestible.Flag.Poison | Ingestible.Flag.FoodItem;
        var bread = _master.Ingestibles.AddNew("Bread");
        bread.Flags = Ingestible.Flag.FoodItem;
        var apple = _master.Ingredients.AddNew("Apple");
        apple.Flags = Ingredient.Flag.FoodItem;
        var root = _master.Ingredients.AddNew("Root");
        var flames = _master.Spells.AddNew("Flames");
        flames.CastType = CastType.Concentration;
        flames.TargetType = TargetType.Aimed;
        var tome = _master.Books.AddNew("Tome");
        tome.Teaches = new BookSpell { Spell = flames.ToNullableLink() };
        var manual = _master.Books.AddNew("Manual");
        manual.Teaches = new BookSkill { Skill = Skill.OneHanded };
        var novel = _master.Books.AddNew("Novel");
        var black = _master.SoulGems.AddNew("BlackGem");
        black.MajorFlags = SoulGem.MajorFlag.CanHoldNpcSoul;
        black.MaximumCapacity = SoulGem.Level.Grand;
        var petty = _master.SoulGems.AddNew("PettyGem");
        petty.MaximumCapacity = SoulGem.Level.Petty;
        var fire = _master.MagicEffects.AddNew("FireDamage");
        fire.Flags = MagicEffect.Flag.Hostile;
        fire.ResistValue = ActorValue.ResistFire;
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = $"""
            Keyword = PS_Poison|Potion|NONE|P
            Keyword = PS_Food|Potion|NONE|F
            Keyword = PS_IngredientFood|Ingredient|NONE|F
            Keyword = PS_AnyIngredient|Ingredient|NONE|F,P
            Keyword = PS_SpellBook|Book|NONE|S
            Keyword = PS_SkillBook|Book|NONE|AV,-S
            Keyword = PS_Skill|Book|NONE|18
            Keyword = PS_Black|Soul Gem|NONE|BLACK,GEM(5)
            Keyword = PS_Concentration|Spell|NONE|CT(2),D(2)
            Keyword = PS_Hostile|Magic Effect|NONE|H,R({(int)ActorValue.ResistFire}),21
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<string> Added(IMajorRecordGetter record) =>
            layer.ExpandDeclared(modlist.Context(record)).Select(e => e.Change).OfType<AddKeyword>().Select(a => ((RuntimeKeyword)a.Keyword).EditorId);

        Added(poison).ShouldBe(["PS_Poison"]);
        Added(bread).ShouldBe(["PS_Food"]);
        Added(apple).ShouldBe(["PS_IngredientFood", "PS_AnyIngredient"], ignoreOrder: true);
        Added(root).ShouldBe(["PS_AnyIngredient"]);
        Added(tome).ShouldBe(["PS_SpellBook"]);
        Added(manual).ShouldBe(["PS_SkillBook", "PS_Skill"], ignoreOrder: true);
        Added(novel).ShouldBe(["PS_Skill"]);
        Added(black).ShouldBe(["PS_Black"]);
        Added(petty).ShouldBeEmpty();
        Added(flames).ShouldBe(["PS_Concentration"]);
        Added(fire).ShouldBe(["PS_Hostile"]);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(traits)");
    }

    [Fact]
    public void ARuntimeFormIdResolvesWithinTheGamesOwnMastersAndIsLeftUndecidedPastThem()
    {
        var marker = _master.Keywords.AddNew("Marker");
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var boots = Armor("Boots", "Boots", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = $"""
            Keyword = PS_ByRuntimeId|Armor|0x{helmet.FormKey.ID:X8}
            Keyword = 0x{marker.FormKey.ID:X8}|Armor|0x{boots.FormKey.ID:X8}
            Keyword = PS_PastMasters|Armor|0x05000800
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).Select(e => e.Change).ShouldBe([new AddKeyword(new RuntimeKeyword("PS_ByRuntimeId"))]);
        layer.ExpandDeclared(modlist.Context(boots)).Select(e => e.Change).ShouldBe([new AddKeyword(new KeywordForm(marker.FormKey))]);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(runtimeFormId)");
    }

    [Fact]
    public void AllHexTextIsAFormIdOnlyWithAPrefix()
    {
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = """
            Keyword = Bee|Armor|NONE
            Keyword = 0xBee|Armor|NONE
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe([new Edit(helmet.FormKey, new AddKeyword(new RuntimeKeyword("Bee")))]);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("runtime form ID");
    }

    [Fact]
    public void AWholeEditorIdOrNameMatchesWhateverItsCase()
    {
        var helmet = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor);
        var boots = Armor("IronBoots", "Iron Boots", ArmorType.HeavyArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary["SKSE/Plugins/po3_Tweaks.dll"] = [];
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_ById|Armor|IRONHELMET
            Keyword = PS_ByName|Armor|iron boots
            Keyword = PS_Part|Armor|Iron
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe([new Edit(helmet.FormKey, new AddKeyword(new RuntimeKeyword("PS_ById")))]);
        layer.ExpandDeclared(modlist.Context(boots)).ShouldBe([new Edit(boots.FormKey, new AddKeyword(new RuntimeKeyword("PS_ByName")))]);
    }

    private Armor Armor(string editorId, string name, ArmorType type, params Keyword[] keywords)
    {
        var armor = _master.Armors.AddNew(editorId);
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { ArmorType = type };
        armor.Keywords = [.. keywords.Select(k => k.ToLink())];
        return armor;
    }

    [Fact]
    public void ALineWithAChanceIsPossibleAndSoAreLinesThatTestItsKeyword()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var iron = master.Armors.AddNew("Iron");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_Maybe|Armor|NONE|NONE|50
            Keyword = PS_Chained|Armor|PS_Maybe
            Keyword = PS_Twice|Armor|NONE|NONE|20
            Keyword = PS_Twice|Armor|NONE
            Keyword = PS_Sure|Armor|NONE
            """;
        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Matches(modlist.Context(iron)).Select(m => (m.Source.Line, m.Decided, m.Roll?.Percent)).ShouldBe(
            [(1, false, 50), (2, false, 100), (3, false, 20), (4, true, null), (5, true, null)], ignoreOrder: true);
        layer.Expand(modlist.Context(iron)).Select(e => e.Source.Line).ShouldBe([4, 5], ignoreOrder: true);
    }

    [Fact]
    public void ALineOnAKeywordTheRecordMayGainIsRunAgainWhenItChanges()
    {
        var iron = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = "Keyword = PS_Maybe|Armor|NONE|NONE|50";
        var before = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        modlist.Files["A_KID.ini"] = "Keyword = PS_Maybe|Armor|NONE|NONE|50\nKeyword = PS_After|Armor|PS_Maybe";
        var after = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        var context = modlist.Context(iron);

        after.ExpandsAsBefore(before, context, before.Outcome(context)).ShouldBeFalse();
        after.Outcome(context).Edits.ShouldBeEmpty();
        after.Outcome(context).All.Count().ShouldBe(2);
    }
}
