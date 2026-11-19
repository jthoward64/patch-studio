// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>The status TNG gives armors from its ini files and settings as it checks every armor once the game's data is loaded (Core.cpp:1017-1081).</summary>
/// <remarks>The status TNG works out for the armors no line names, from slot 52 and its own settings, is not reproduced.</remarks>
/// <param name="modlist">The modlist.</param>
/// <param name="plugin">TNG's plugin.</param>
/// <param name="inis">What TNG reads from its files.</param>
internal sealed class TngRuntimeLayer(IModlistContext modlist, ModKey plugin, TngInis inis) : RuleRunLayer
{
    private const int BodySlot = 32;
    private const int GenitalSlot = 52;
    private const string ArmorAddon = "ArmorAddon";

    // the race an armor must be for unless TNG has marked its own (Util.h:148, Core.cpp:1057)
    private static readonly FormKey DefaultRace = new(ModKey.FromFileName("Skyrim.esm"), 0x19);

    private readonly IReadOnlyList<FormKey> _settled = TngFramework.Settled(plugin);
    private readonly RuntimeRead<IReadOnlySet<FormKey>?> _genitalAddons =
        new(records => records?.All(ArmorAddon).Where(a => a.BipedSlots?.Contains(GenitalSlot) == true).Select(a => a.FormKey).ToHashSet());

    public override RuntimeLayerInfo Info { get; } = TngFramework.Identity.Layer(
        new HashSet<Type> { typeof(AddKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "TheNewGentleman.dll"), Strings.LayerDescription, new HashSet<string> { ArmorAddon });

    public override IReadOnlyList<string> Problems => [];

    public override IReadOnlySet<string> ProblemFiles => new HashSet<string>();

    public override IReadOnlyList<Rule> Rules => [.. inis.Entries.Select(AsRule).OfType<Rule>()];

    public override void Connect(IRuntimeRecords records) => _genitalAddons.Connect(records);

    protected override RuleRun? Run(IRecordContext record)
    {
        if (record.RecordType != "Armor")
        {
            return null;
        }
        var run = new RuleRun(record, modlist);
        var armor = run.Current;
        var loc = TngLoc.Of(record.FormKey);
        if (_settled.Any(armor.Keywords.Contains)
            || armor.Entries(RecordList.ArmorAddons) is not { Count: > 0 } addons
            || armor.Link(RecordLink.Race) is not { } race
            || inis.IsSkin(loc)
            || armor.BipedSlots?.Contains(GenitalSlot) == true
            || _genitalAddons.Value?.Overlaps(addons) == true
            || inis.StatusOf(loc, () => armor.BipedSlots?.Contains(BodySlot) == true) is not { } entry)
        {
            return null;
        }
        IReadOnlyList<Change> changes = [new AddKeyword(new KeywordForm(entry.Status.Keyword(plugin)))];
        // TNG marks the other races it serves as it runs, and addons' slots are known once the host hands the layer them
        if (race != DefaultRace || _genitalAddons.Value is null)
        {
            run.Undecided(changes, entry.Source);
        }
        else
        {
            run.Apply(changes, entry.Source);
        }
        return run;
    }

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
