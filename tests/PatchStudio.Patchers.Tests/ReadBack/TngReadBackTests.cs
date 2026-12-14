// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class TngReadBackTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _tng = new(ModKey.FromFileName("TheNewGentleman.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);
    private readonly Race _race;
    private readonly ArmorAddon _addon;

    public TngReadBackTests()
    {
        _race = new Race(new FormKey(_master.ModKey, 0x19), SkyrimRelease.SkyrimSE) { EditorID = "DefaultRace" };
        _master.Races.Add(_race);
        foreach (var (id, editorId) in new (uint, string)[] { (0xFF3, "TNG_Ignored"), (0xFFB, "TNG_RevealingOnlyWomen"), (0xFFC, "TNG_RevealingOnlyMen"), (0xFFD, "TNG_Covering"), (0xFFE, "TNG_Underwear"), (0xFFF, "TNG_Revealing") })
        {
            _tng.Keywords.Add(new Keyword(new FormKey(_tng.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
        _addon = _master.ArmorAddons.AddNew("Addon");
        _addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
    }

    [Fact]
    public void EveryStatusReadsBackAsTheSameKeyword()
    {
        (IMajorRecordGetter, Change)[] edits =
        [
            .. new (string Armor, uint Status)[] { ("Covering", 0xFFD), ("Revealing", 0xFFF), ("Women", 0xFFB), ("Men", 0xFFC) }
                .Select(s => ((IMajorRecordGetter)Armor(s.Armor), (Change)new AddKeyword(new KeywordForm(new FormKey(_tng.ModKey, s.Status))))),
        ];
        var readBack = new WriterReadBack("tng", () => new TestModlist(GameRelease.SkyrimSE, _master, _tng, _mod));

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits, after => new TestRecords(after, _race, _addon));
    }

    private Armor Armor(string editorId)
    {
        var armor = _mod.Armors.AddNew(editorId);
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        armor.Race.SetTo(_race);
        armor.Armature.Add(_addon);
        return armor;
    }
}
