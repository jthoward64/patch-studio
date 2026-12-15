// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Aaf;

public sealed class AafPatcherTests
{
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);

    private Keyword Keyword(uint id, string editorId)
    {
        var keyword = new Keyword(new FormKey(_mod.ModKey, id), Fallout4Release.Fallout4) { EditorID = editorId };
        _mod.Keywords.Add(keyword);
        return keyword;
    }

    [Fact]
    public void OffersTheKeywordsAafsAndNafsProtectedEquipmentFilesNameAsTheyReadThem()
    {
        var wet = Keyword(0xC4, "PS_Wet");
        var cuffs = Keyword(0x2E11, "PS_NoStrip");
        Keyword(0x805, "PS_Bridge");
        Keyword(0x806, "PS_Deep");
        Keyword(0x807, "PS_Broken");
        var armor = _mod.Armors.AddNew("Armor");
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["AAF/A_protectedEquipmentData.xml"] = """
            <protectedEquipmentData xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="common.xsd">
            <defaults />
            <condition>
                <protectKeyword form="C4" source="Mod.esp"/>
                <protectKeyword form="C5" source="Missing.esp"/>
                <protectKeyword form="800" source="Mod.esp"/>
                <protectKeyword source="Mod.esp"/>
            </condition>
            </protectedEquipmentData>
            """;
        modlist.Files["AAF/B_protectedEquipmentData.xml"] = """
            <meta title="B_protectedEquipmentData.xml" version="1.0" dataSet="protectedEquipment"/>
            <defaults />
            <condition>
                <protectKeyword form="09002E11" source="mod.ESP"/>
            </condition>
            """;
        modlist.Files["NAF/Out/protected.xml"] = """<protectedEquipmentData><condition><protectKeyword form="0x805" source="mod.esp"/></condition></protectedEquipmentData>""";
        modlist.Files["AAF/Sub/C_protectedEquipmentData.xml"] = """<condition><protectKeyword form="806" source="Mod.esp"/></condition>""";
        modlist.Files["AAF/D_protectedEquipmentData.xml"] = """<condition><protectKeyword form="807" source="Mod.esp"/><condition>""";
        modlist.Files["AAF/E_protectedEquipmentData.xml"] = """<condition><protectKeyword form="806" source="Mod.esp"/></condition>""";
        modlist.Archived.Add("AAF/E_protectedEquipmentData.xml");

        var traits = BuiltPatchers.Open("aaf", modlist).Traits;

        traits.Select(t => t.Info.Name).ShouldBe(["PS_Bridge", "PS_NoStrip", "PS_Wet"]);
        traits.ShouldAllBe(t => t.Info.Group == "AAF" && t.Info.ExclusiveGroup == null);
        traits[2].Info.Description.ShouldNotBeNull().ShouldContain("AAF/A_protectedEquipmentData.xml");
        traits[1].Expand(modlist.Context(armor)).ShouldBe([new Edit(armor.FormKey, new AddKeyword(new KeywordForm(cuffs.FormKey)))]);
        traits[0].AppliesTo(modlist.Context(armor)).ShouldBeTrue();
        DeclaredTypes.ShouldCover(traits[0], modlist, _mod);
        traits[0].AppliesTo(modlist.Context(wet)).ShouldBeFalse();
    }

    [Fact]
    public void DoesNotOpenWithoutAProtectedKeyword()
    {
        Keyword(0xC4, "PS_Wet");
        var opening = BuiltPatchers.Get("aaf").Open(new TestModlist(GameRelease.Fallout4, _mod), NullLogger.Instance);

        opening.Session.ShouldBeNull();
        opening.Reason.ShouldNotBeNull();
    }
}
