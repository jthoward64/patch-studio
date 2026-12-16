// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kid;

public sealed class KidWriterTests
{
    [Fact]
    public void WritesOneRulePerKeywordAndTypeFilteredByForm()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var a = master.Armors.AddNew("A");
        var b = master.Armors.AddNew("B");
        var book = master.Books.AddNew("Book");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("kid", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(b.FormKey, new AddKeyword(new KeywordForm(heavy.FormKey))),
            new Edit(a.FormKey, new AddKeyword(new KeywordForm(heavy.FormKey))),
            new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("PS_New"))),
            new Edit(book.FormKey, new AddKeyword(new KeywordForm(heavy.FormKey))),
        ];
        var records = new IRecordContext[] { modlist.Context(a), modlist.Context(b), modlist.Context(book) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        writer.CanExpress(new Edit(a.FormKey, new RemoveKeyword(new KeywordForm(heavy.FormKey))), records[a.FormKey]).ShouldBeFalse();
        writer.CanExpress(edits[0], modlist.Context(heavy)).ShouldBeFalse();
        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("0xBEE"))), records[a.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("Bee"))), records[a.FormKey]).ShouldBeTrue();
        var result = writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out_KID.ini"]);
        output.Lines("Out_KID.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"Keyword = ArmorHeavy|Armor|0x{a.FormKey.ID:X}~Skyrim.esm,0x{b.FormKey.ID:X}~Skyrim.esm|NONE|100",
            $"Keyword = PS_New|Armor|0x{a.FormKey.ID:X}~Skyrim.esm|NONE|100",
            $"Keyword = ArmorHeavy|Book|0x{book.FormKey.ID:X}~Skyrim.esm|NONE|100",
        ]);
    }

    [Fact]
    public void ARuntimeKeywordTheLoadOrderNowHasIsWrittenByTheEditorIdThatFindsIt()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        master.Keywords.AddNew("PS_Dup");
        var later = new SkyrimMod(ModKey.FromFileName("Later.esp"), SkyrimRelease.SkyrimSE);
        later.Keywords.AddNew("PS_Dup");
        var armor = master.Armors.AddNew("A");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master, later);
        var writer = BuiltPatchers.Open("kid", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(armor) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        writer.Write(new WriteRequest([new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("PS_Dup")))], records, modlist, new FolderFiles(output.Root), "Out"));

        // the editor ID finds the later plugin's keyword, as the load order's lookup does
        modlist.FindKeyword("PS_Dup").ShouldBe(new FormKey(later.ModKey, 0x800));
        output.Lines("Out_KID.ini")[1].ShouldBe($"Keyword = PS_Dup|Armor|0x{armor.FormKey.ID:X}~Skyrim.esm|NONE|100");
    }

    [Fact]
    public void ALoadedKeywordWhoseEditorIdKidWouldMisreadIsWrittenByIdAndReadsBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        string[] misread = ["0xBEEF", "Has|Bar", "Has~Tilde", "Has,Comma", "Has Space"];
        var keywords = misread.Append("Plain").Select(id => master.Keywords.AddNew(id)).ToList();
        var armor = master.Armors.AddNew("A");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("kid", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(armor) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        Change[] changes = [.. keywords.Select(k => new AddKeyword(new KeywordForm(k.FormKey)))];

        writer.Write(new WriteRequest([.. changes.Select(c => new Edit(armor.FormKey, c))], records, modlist, new FolderFiles(output.Root), "Out")).Problems.ShouldBeEmpty();

        var lines = output.Lines("Out_KID.ini");
        lines.ShouldContain($"Keyword = Plain|Armor|0x{armor.FormKey.ID:X}~Skyrim.esm|NONE|100");
        lines.Count(l => l.StartsWith("Keyword = 0x", StringComparison.Ordinal) && l.Contains("~Skyrim.esm|Armor|", StringComparison.Ordinal)).ShouldBe(misread.Length);
        var reread = new TestModlist(GameRelease.SkyrimSE, master);
        reread.Files["Out_KID.ini"] = string.Join('\n', lines);
        var layer = BuiltPatchers.Open("kid", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(reread.Context(armor)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
        layer.Problems.ShouldBeEmpty();
    }
}
