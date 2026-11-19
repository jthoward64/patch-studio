// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Export;

public sealed class ConflictTextTests
{
    private static readonly FormKey Heavy = FormKey.Factory("000800:Skyrim.esm");

    [Fact]
    public void WordsEveryAspectNamingItsForms()
    {
        ConflictAspect[] every =
        [
            new KeywordAspect(new KeywordForm(Heavy)), new KeywordAspect(new RuntimeKeyword("Made")), new NameAspect(), new DescriptionAspect(), new FieldAspect(RecordField.Weight),
            new LinkAspect(RecordLink.Location), new FlagAspect(RecordFlagKind.InitiallyDisabled), new EntryAspect(RecordList.Factions, Heavy),
            new AttachParentSlotAspect(Heavy), new ObjectModPropertyAspect("Damage"), new SlotAspect(32),
        ];
        var kinds = typeof(ConflictAspect).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ConflictAspect)) && !t.IsAbstract);
        every.Select(a => a.GetType()).Distinct().ShouldBe(kinds, ignoreOrder: true);

        every.Select(a => ConflictText.Of(a, _ => "ArmorHeavy")).ShouldAllBe(t => !t.Contains("Aspect", StringComparison.Ordinal));
        ConflictText.Of(new KeywordAspect(new KeywordForm(Heavy)), _ => "ArmorHeavy").ShouldBe("keyword ArmorHeavy");
        ConflictText.Forms(every).ShouldBe([Heavy]);
    }

    [Fact]
    public void NamesPatchStudiosOwnWritersAndKeepsAPatchersName()
    {
        WriterText.Name(new WriterInfo(EspWriter.Id, EspWriter.Id)).ShouldBe("Plugin");
        WriterText.Name(new WriterInfo(SpriggitWriter.Id, SpriggitWriter.Id)).ShouldBe("Spriggit");
        WriterText.Name(new WriterInfo("kid", "Keyword Item Distributor (KID)")).ShouldBe("Keyword Item Distributor (KID)");
    }
}
