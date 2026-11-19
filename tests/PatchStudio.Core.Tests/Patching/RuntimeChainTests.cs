// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RuntimeChainTests
{
    private static readonly RuleSource Line = new("a_KID.ini", 3);

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly TestModlist _modlist;
    private readonly Armor _cuirass;
    private readonly Weapon _sword;
    private ILookup<FormKey, AppliedEdit> _edits = Array.Empty<AppliedEdit>().ToLookup(e => e.Edit.Target);

    public RuntimeChainTests()
    {
        _cuirass = _master.Armors.AddNew("Cuirass");
        _cuirass.Name = "Cuirass";
        _sword = _master.Weapons.AddNew("Sword");
        _sword.Name = "Sword";
        _modlist = new TestModlist(GameRelease.SkyrimSE, _master);
    }

    [Fact]
    public void EachLayerIsHandedTheRecordAsTheProjectAndTheLayersBeforeLeaveItAndOnlyAsManyRunAsAsked()
    {
        var seen = new List<string?>();
        Layer Names(string tag) => new(r =>
        {
            seen.Add(r.Name);
            return [new Edit(r.FormKey, new SetName(r.Name + tag))];
        }, typeof(SetName));
        var chain = Chain(Names("+a"), Names("+b"));
        _edits = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Plate"))) }.ToLookup(e => e.Edit.Target);
        var record = _modlist.Context(_cuirass);

        chain.Effects(record, 0, _edits).ShouldBeEmpty();
        seen.ShouldBeEmpty();
        chain.Effects(record, 1, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Plate+a")]);
        var both = chain.Effects(record, 2, _edits);

        both.Select(e => e.Edit.Change).ShouldBe([new SetName("Plate+a"), new SetName("Plate+a+b")]);
        both.Select(e => e.Origin).ShouldAllBe(o => o == new RuntimeOrigin("layer", Line, "Mod of a_KID.ini"));
        seen.ShouldBe(["Plate", "Plate+a"]);
        chain.Effects(record, 2, _edits).ShouldBeSameAs(both);
        seen.Count.ShouldBe(2);
    }

    [Fact]
    public void ALayersEditsOfKindsItDidNotDeclareAreLeftOutAndOneThatThrowsDoesNothing()
    {
        var chain = Chain(
            new Layer(r => [new Edit(r.FormKey, new SetName("Named")), new Edit(r.FormKey, new SetField(RecordField.Weight, 1))], typeof(SetField)),
            new Layer(_ => throw new InvalidOperationException("broken"), typeof(SetName)),
            new Layer(r => [new Edit(r.FormKey, new SetField(RecordField.Value, r.Field(RecordField.Weight) ?? -1))], typeof(SetField)));

        chain.Effects(_modlist.Context(_cuirass), 3, _edits).Select(e => e.Edit.Change).ShouldBe([new SetField(RecordField.Weight, 1), new SetField(RecordField.Value, 1)]);
        chain.Matches(_modlist.Context(_cuirass), _edits).ShouldBeEmpty();
    }

    [Fact]
    public void ARecordsRunIsKeptWhileItsEditsAreTheSameAndALayerReadingOtherRecordsRunsAgainWhenAnyEditChanges()
    {
        var (plain, reading) = (0, 0);
        IRuntimeRecords? records = null;
        var reader = new Layer(
            r =>
            {
                reading++;
                return [new Edit(r.FormKey, new SetName(string.Join(',', records!.All("Weapon").Select(w => w.Name))))];
            }, typeof(SetName))
        { Reads = new HashSet<string> { "Weapon" }, Connected = r => records = r };
        var chain = Chain(
            new Layer(r =>
            {
                plain++;
                return [new Edit(r.FormKey, new SetName(r.Name + "!"))];
            }, typeof(SetName)),
            reader);
        var cuirass = _modlist.Context(_cuirass);

        chain.Effects(cuirass, 2, _edits).Select(e => e.Edit.Change).Last().ShouldBe(new SetName("Sword!"));
        chain.Effects(cuirass, 2, _edits);
        (plain, reading).ShouldBe((2, 1));
        var version = records!.Version;

        _edits = new[] { AppliedEdit.Manual(new Edit(_sword.FormKey, new SetName("Blade"))) }.ToLookup(e => e.Edit.Target);

        records.Version.ShouldBeGreaterThan(version);
        chain.Effects(cuirass, 2, _edits).Select(e => e.Edit.Change).Last().ShouldBe(new SetName("Blade!"));
        (plain, reading).ShouldBe((3, 2));
        Should.Throw<ArgumentException>(() => records.All("Armor"));
    }

    private RuntimeChain Chain(params IRuntimeLayer[] layers) =>
        new(layers, _modlist, path => $"Mod of {path}", type => type == "Weapon" ? [_modlist.Context(_sword)] : [], () => _edits);

    private sealed class Layer(Func<IRecordContext, IEnumerable<Edit>> expand, params Type[] changes) : IRuntimeLayer
    {
        public IReadOnlySet<string>? Reads { get; init; }

        public Action<IRuntimeRecords>? Connected { get; init; }

        public RuntimeLayerInfo Info => new("layer", changes.ToHashSet(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "layer.dll"), Reads: Reads);

        public IReadOnlyList<string> Problems => [];

        public void Connect(IRuntimeRecords records) => Connected?.Invoke(records);

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => expand(record).Select(e => new RuntimeEdit(e, Line));
    }
}
