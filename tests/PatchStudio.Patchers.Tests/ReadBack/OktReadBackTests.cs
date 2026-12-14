// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class OktReadBackTests
{
    [Fact]
    public void KeywordsAddedAndTakenOffArmorsImportAsTheSameEdits()
    {
        var andd = new SkyrimMod(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
        var armors = new SkyrimMod(ModKey.FromFileName("Armors.esp"), SkyrimRelease.SkyrimSE);
        var bra = andd.Keywords.AddNew("AND_Bra");
        var old = armors.Keywords.AddNew("Old");
        var top = armors.Armors.AddNew("Top");
        top.Keywords = [old.ToLink()];
        var skirt = armors.Armors.AddNew("Skirt");
        (IMajorRecordGetter, Change)[] edits =
        [
            (top, new AddKeyword(new KeywordForm(bra.FormKey))),
            (top, new AddKeyword(new RuntimeKeyword("PS_Made"))),
            (top, new RemoveKeyword(new KeywordForm(old.FormKey))),
            (skirt, new AddKeyword(new KeywordForm(bra.FormKey))),
        ];
        var readBack = new WriterReadBack("okt", () => new TestModlist(GameRelease.SkyrimSE, andd, armors));

        readBack.Write(edits);

        readBack.ShouldImportAsWritten(edits);
    }
}
