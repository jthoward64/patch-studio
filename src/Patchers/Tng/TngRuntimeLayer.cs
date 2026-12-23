// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>The status TNG gives armors from its ini files and settings as it checks every armor once the game's data is loaded (Core.cpp:1017-1081).</summary>
/// <remarks>
/// The status TNG works out for the armors no line names, from slot 52 and its own settings, is not reproduced; the status it gives a body armor
/// carrying <c>SOS_Revealing</c> that no line names, and its covering Dragonborn armor, are.
/// </remarks>
/// <param name="modlist">The modlist.</param>
/// <param name="plugin">TNG's plugin.</param>
/// <param name="inis">What TNG reads from its files.</param>
internal sealed class TngRuntimeLayer(IModlistContext modlist, ModKey plugin, TngInis inis) : RuleRunLayer
{
    private const int BodySlot = 32;
    private const int GenitalSlot = 52;
    private const string ArmorAddon = "ArmorAddon";
    private const string SosRevealing = "SOS_Revealing";

    // the armor TNG always marks covering before it checks the rest, taking off any status it had (Core.h:49, Core.cpp:1028-1033)
    private static readonly FormKey HardCodedCovering = new(ModKey.FromFileName("Dragonborn.esm"), 0x3D306);

    // the keywords TNG takes off it: RevealingF through Revealing, and Ignored (Util.h:60-80)
    private static readonly uint[] TakenOffCovering = [0xFFB, 0xFFC, 0xFFD, 0xFFE, 0xFFF, 0xFF3];

    private static readonly RuleSource Hardcoded = new("TheNewGentleman.dll", 0);
    private static readonly RuleSource SosKeyword = new(SosRevealing, 0);

    // the race an armor must be for unless TNG has marked its own (Util.h:148, Core.cpp:1057)
    private static readonly FormKey DefaultRace = new(ModKey.FromFileName("Skyrim.esm"), 0x19);

    private readonly IReadOnlyList<FormKey> _settled = TngFramework.Settled(plugin);
    private readonly RuntimeRead<IReadOnlySet<FormKey>?> _genitalAddons =
        new(records => records?.All(ArmorAddon).Where(a => a.BipedSlots?.Contains(GenitalSlot) == true).Select(a => a.FormKey).ToHashSet());

    public override RuntimeLayerInfo Info { get; } = TngFramework.Identity.Layer(
        new HashSet<Type> { typeof(AddKeyword), typeof(RemoveKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "TheNewGentleman.dll"), Strings.LayerDescription, new HashSet<string> { ArmorAddon }, new HashSet<string> { "Armor" },
        new HashSet<string> { "Armor" });

    public override IReadOnlyList<UnreadLines> Problems => [];

    public override IReadOnlyList<Rule> Rules => [.. inis.Entries.Select(AsRule).OfType<Rule>()];

    public override void Connect(IRuntimeRecords records) => _genitalAddons.Connect(records);

    protected override bool Leaves(string recordType) => recordType != "Armor";

    protected override RuleRun? Run(IRecordContext record)
    {
        if (record.RecordType != "Armor")
        {
            return null;
        }
        var run = new RuleRun(record, modlist);
        var armor = run.Current;
        if (record.FormKey == HardCodedCovering)
        {
            run.Apply(
                [
                    .. TakenOffCovering.Select(id => new FormKey(plugin, id)).Where(armor.Keywords.Contains).Select(k => (Change)new RemoveKeyword(new KeywordForm(k))),
                    new AddKeyword(new KeywordForm(TngStatus.Covering.Keyword(plugin))),
                ],
                Hardcoded);
            return run;
        }
        var entry = Entry(armor);
        if (armor.Possible is { } possible && Entry(possible) is var may && !Equals(may, entry))
        {
            foreach (var either in new[] { entry, may }.OfType<TngEntry>())
            {
                run.Possible(Gives(either), either.Source, 100);
            }
            return run;
        }
        if (entry is null)
        {
            return null;
        }
        // TNG marks the other races it serves as it runs, addons' slots are known once the host hands the layer them, and a keyword another
        // framework or the project gives may come after TNG looks
        if (armor.Link(RecordLink.Race) != DefaultRace || _genitalAddons.Value is null || (entry.Source == SosKeyword && !PluginGivesSos(record)))
        {
            run.Undecided(Gives(entry), entry.Source);
        }
        else
        {
            run.Apply(Gives(entry), entry.Source);
        }
        return run;
    }

    private Change[] Gives(TngEntry entry) => [new AddKeyword(new KeywordForm(entry.Status.Keyword(plugin)))];

    // what decides the armor's status; null for one TNG leaves alone
    private TngEntry? Entry(EffectiveContext armor)
    {
        var loc = TngLoc.Of(armor.FormKey);
        return _settled.Any(armor.Keywords.Contains)
            || armor.Entries(RecordList.ArmorAddons) is not { Count: > 0 } addons
            || armor.Link(RecordLink.Race) is null
            || inis.IsSkin(loc)
            || armor.BipedSlots?.Contains(GenitalSlot) == true
            || _genitalAddons.Value?.Overlaps(addons) == true
            ? null
            : inis.StatusOf(loc, () => armor.BipedSlots?.Contains(BodySlot) == true) ?? Sos(armor);
    }

    // the status TNG gives a body armor carrying SOS_Revealing, in any case, that no line names (Inis.cpp:488)
    private static TngEntry? Sos(EffectiveContext armor) =>
        armor.BipedSlots?.Contains(BodySlot) == true && armor.KeywordEditorIds.Any(IsSos) ? new TngEntry(TngStatus.Revealing, SosKeyword, null, null) : null;

    // the plugin's own record gives it, rather than a framework or the project
    private bool PluginGivesSos(IRecordContext record) =>
        modlist.Record(record.FormKey, record.RecordType) is { } own && own.Keywords.Select(modlist.KeywordEditorId).OfType<string>().Any(IsSos);

    private static bool IsSos(string editorId) => string.Equals(editorId, SosRevealing, StringComparison.OrdinalIgnoreCase);

    // as far as filters say what TNG asks of the armor
    private Rule? AsRule(TngEntry entry)
    {
        RuleFilter? target = entry.Armor is { } armor
            ? FormRefs.Local(armor.Plugin, armor.Id, modlist) is { } form ? new AllOf([new FormIs(form), new DefinedIn(armor.Plugin, TextCase.Exact)]) : null
            : new DefinedIn(entry.Plugin!, TextCase.Exact);
        return target is null ? null : new Rule(
            new AllOf([
                new RecordTypeIs("Armor"), target, new Negated(new HasBipedSlot(GenitalSlot)),
                .. entry.NeedsBody ? [new HasBipedSlot(BodySlot)] : Array.Empty<RuleFilter>(),
                .. _settled.Select(k => (RuleFilter)new Negated(new HasKeyword(new KeywordForm(k)))),
            ]),
            [new AddKeyword(new KeywordForm(entry.Status.Keyword(plugin)))],
            entry.Source);
    }
}
