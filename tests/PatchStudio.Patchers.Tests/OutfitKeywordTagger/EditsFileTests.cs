// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.OutfitKeywordTagger;

public sealed class EditsFileTests
{
    private const string Path = "SKSE/Plugins/OutfitKeywordTagger/Edits.json";

    private readonly SkyrimMod _andd = new(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _armors = new(ModKey.FromFileName("Armors.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void TheInstalledEditsAreNotARuntimeLayerAndExportsMergeIntoThem()
    {
        var bra = _andd.Keywords.AddNew("AND_Bra");
        var old = _armors.Keywords.AddNew("Old");
        var top = _armors.Armors.AddNew("Top");
        top.Name = "Top";
        top.Keywords = [old.ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd, _armors);
        static string Key(FormKey k) => $"{k.ModKey.FileName}|0x{k.ID:X}";
        modlist.Files[Path] = $$$"""
            {"version": 1, "extra": "kept", "armors": {
              "{{{Key(top.FormKey)}}}": {"name": "Top", "add": ["{{{Key(bra.FormKey)}}}", "*|Nobody"], "remove": ["{{{Key(old.FormKey)}}}"]},
              "Other.esp|0x900": {"name": "Other", "add": [], "remove": []}}
            }
            """;
        var session = BuiltPatchers.Open("okt", modlist);

        session.RuntimeLayers.ShouldBeEmpty();

        var writer = session.Writers.ShouldHaveSingleItem();
        using var output = new TempTree();
        var records = new Dictionary<FormKey, IRecordContext> { [top.FormKey] = modlist.Context(top) };
        Edit[] edits = [new Edit(top.FormKey, new AddKeyword(new RuntimeKeyword("PS_X"))), new Edit(top.FormKey, new RemoveKeyword(new KeywordForm(bra.FormKey)))];
        var result = writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        result.Files.ShouldBe([Path]);
        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<PatcherText>().Text.ShouldContain("2 armors");
        var written = JsonNode.Parse(string.Join('\n', output.Lines(Path)))!;
        written["extra"]!.GetValue<string>().ShouldBe("kept");
        written["armors"]!["Other.esp|0x900"].ShouldNotBeNull();
        var entry = written["armors"]![Key(top.FormKey)]!;
        entry["add"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe(["*|Nobody", "*|PS_X"]);
        entry["remove"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe([Key(old.FormKey), Key(bra.FormKey)]);
    }

    [Fact]
    public void TheImporterBringsTheTaggedKeywordsInAndSaysWhatItSkipped()
    {
        var bra = _andd.Keywords.AddNew("AND_Bra");
        var old = _armors.Keywords.AddNew("Old");
        var top = _armors.Armors.AddNew("Top");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd, _armors);
        static string Key(FormKey k) => $"{k.ModKey.FileName}|0x{k.ID:X}";
        modlist.Files[Path] = $$$"""
            {"version": 1, "armors": {
              "{{{Key(top.FormKey)}}}": {"add": ["{{{Key(bra.FormKey)}}}", "*|Nobody", "Armors.esp|0xFFF"], "remove": ["{{{Key(old.FormKey)}}}"]},
              "Other.esp|0x900": {"add": ["{{{Key(bra.FormKey)}}}"]}}
            }
            """;

        var imported = BuiltPatchers.Open("okt", modlist).Importers.ShouldHaveSingleItem().Import();

        imported.Edits.ShouldBe(
        [
            new Edit(top.FormKey, new AddKeyword(new KeywordForm(bra.FormKey))),
            new Edit(top.FormKey, new AddKeyword(new RuntimeKeyword("Nobody"))),
            new Edit(top.FormKey, new RemoveKeyword(new KeywordForm(old.FormKey))),
        ]);
        imported.Skipped.ShouldBe([$"{Key(top.FormKey)}: keyword Armors.esp|0xFFF not found in loaded plugins", "Other.esp|0x900: armor not found in loaded plugins"]);
        imported.Files.ShouldBe([Path]);
    }

    [Theory]
    [InlineData("{\"armors\": {", "[]")]
    [InlineData("[1, 2]", null)]
    public void AnInstalledFileAndBackupThatDoNotParseAreNotWrittenOverButSaidToBeUnreadable(string file, string? backup)
    {
        var top = _armors.Armors.AddNew("Top");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd, _armors);
        modlist.Files[Path] = file;
        if (backup is not null)
        {
            modlist.Files[Path + ".bak"] = backup;
        }
        var session = BuiltPatchers.Open("okt", modlist);
        using var output = new TempTree();
        var records = new Dictionary<FormKey, IRecordContext> { [top.FormKey] = modlist.Context(top) };

        var result = session.Writers.ShouldHaveSingleItem().Write(new WriteRequest([new Edit(top.FormKey, new AddKeyword(new RuntimeKeyword("PS_X")))], records, modlist, new FolderFiles(output.Root), "Out"));

        result.Files.ShouldBeEmpty();
        result.Problems.ShouldBe([new PatcherText("Cannot read the installed Edits.json or its backup. No file was written, to avoid replacing them.")]);
        File.Exists(output.Path(Path)).ShouldBeFalse();
        var imported = session.Importers.ShouldHaveSingleItem().Import();
        imported.Edits.ShouldBeEmpty();
        imported.Skipped.ShouldBe(["Cannot read the installed Edits.json or its backup"]);
    }

    [Fact]
    public void WithNoInstalledFileTheWriterWritesAFreshOneAndTheImporterFindsNothing()
    {
        var top = _armors.Armors.AddNew("Top");
        top.Name = "Top";
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd, _armors);
        var session = BuiltPatchers.Open("okt", modlist);
        using var output = new TempTree();
        var records = new Dictionary<FormKey, IRecordContext> { [top.FormKey] = modlist.Context(top) };

        var result = session.Writers.ShouldHaveSingleItem().Write(new WriteRequest([new Edit(top.FormKey, new AddKeyword(new RuntimeKeyword("PS_X")))], records, modlist, new FolderFiles(output.Root), "Out"));

        result.Files.ShouldBe([Path]);
        result.Problems.ShouldBeEmpty();
        JsonNode.Parse(string.Join('\n', output.Lines(Path)))!["armors"]!.AsObject().Count.ShouldBe(1);
        var imported = session.Importers.ShouldHaveSingleItem().Import();
        imported.Edits.ShouldBeEmpty();
        imported.Skipped.ShouldBeEmpty();
    }
}
