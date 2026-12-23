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
    public void ALayerAfterOnesThatGaveTheRecordNothingIsHandedTheRecordTheyWereHandedRatherThanOneWorkedOutAgain()
    {
        var handed = new List<IRecordContext>();
        Layer Seeing() => new(r =>
        {
            handed.Add(r);
            return [];
        }, typeof(SetName));
        var chain = Chain(Seeing(), new Layer(_ => throw new InvalidOperationException("not run"), typeof(SetName)) { Types = new HashSet<string> { "Weapon" } }, Seeing());
        _edits = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Plate"))) }.ToLookup(e => e.Edit.Target);

        chain.Effects(_modlist.Context(_cuirass), 3, _edits).ShouldBeEmpty();

        handed.Count.ShouldBe(2);
        handed[1].ShouldBeSameAs(handed[0]);
        handed[1].Name.ShouldBe("Plate");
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
    public void WhatALayerReadsAcrossRecordsKeepsItsVersionThroughChangesToRecordsOfOtherTypes()
    {
        IRuntimeRecords? records = null;
        var reader = new Layer(_ => [], typeof(SetName)) { Reads = new HashSet<string> { "Weapon" }, Connected = r => records = r };
        _ = Chain(reader);
        var version = records!.Version;

        _edits = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Plate"))) }.ToLookup(e => e.Edit.Target);
        records.Version.ShouldBe(version);

        _edits = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Plate"))), AppliedEdit.Manual(new Edit(_sword.FormKey, new SetName("Blade"))) }
            .ToLookup(e => e.Edit.Target);
        records.Version.ShouldBeGreaterThan(version);
    }

    [Fact]
    public void AReaderKeptAheadOfTheLayersAChainReplacesKeepsTheVersionOfWhatItRead()
    {
        List<IRuntimeRecords> handed = [];
        var reader = new Layer(_ => [], typeof(SetName)) { Reads = new HashSet<string> { "Weapon" }, Connected = handed.Add };
        var later = new Layer(_ => [], typeof(SetName));
        var before = Chain(reader, later);
        var version = handed[^1].Version;

        _ = new RuntimeChain([reader, new Layer(_ => [], typeof(SetName))], _modlist, path => $"Mod of {path}", type => type == "Weapon" ? [_modlist.Context(_sword)] : [], () => _edits, before: before);

        handed.Count.ShouldBe(2);
        handed[^1].Version.ShouldBe(version);
    }

    [Fact]
    public async Task AReaderKeptByTheChainReplacingItAndTheOneBeforeLookUpRecordsAtOnceWithoutSharingWhatEachLookedUp()
    {
        var types = Enumerable.Range(0, 400).Select(i => $"Type{i}").ToList();
        for (var round = 0; round < 40; round++)
        {
            List<IRuntimeRecords> handed = [];
            var reader = new Layer(_ => [], typeof(SetName)) { Reads = types.ToHashSet(), Connected = handed.Add };
            var before = Chain(_ => [], reader, new Layer(_ => [], typeof(SetName)));
            handed[0].Record(_sword.FormKey, types[0]);
            _ = new RuntimeChain([reader, new Layer(_ => [], typeof(SetName))], _modlist, path => $"Mod of {path}", _ => [], () => _edits, before: before);
            using var start = new Barrier(2);

            await Task.WhenAll(handed.Select((records, side) => Task.Run(() =>
            {
                start.SignalAndWait(TestContext.Current.CancellationToken);
                foreach (var type in types.Skip(1 + side).Where((_, i) => i % 2 == 0).Concat(types))
                {
                    records.Record(_sword.FormKey, type).ShouldBeNull();
                }
            }, TestContext.Current.CancellationToken))).WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }

    [Fact]
    public void ARecordTheProjectCreatesWithoutEditsOrTakesBackIsFoundOrNotByAReaderThatReadItsTypeBeforeAndByOneKeptAfterAFrameworkLayerEdit()
    {
        List<IRuntimeRecords> handed = [];
        var reader = new Layer(_ => [], typeof(SetName)) { Reads = new HashSet<string> { "Weapon" }, Connected = handed.Add };
        var made = _master.Weapons.AddNew("Made");
        List<IRecordContext> weapons = [_modlist.Context(_sword)];
        IReadOnlyDictionary<FormKey, IRecordContext> created = new Dictionary<FormKey, IRecordContext>();
        RuntimeChain Made(RuntimeChain? before) =>
            new([reader, new Layer(_ => [], typeof(SetName))], _modlist, path => $"Mod of {path}", type => type == "Weapon" ? [.. weapons] : [], () => _edits, before: before,
                created: () => created);
        var before = Made(null);
        handed[^1].Record(made.FormKey, "Weapon").ShouldBeNull();

        weapons.Add(_modlist.Context(made));
        (created, _edits) = (new Dictionary<FormKey, IRecordContext> { [made.FormKey] = weapons[1] }, Array.Empty<AppliedEdit>().ToLookup(e => e.Edit.Target));
        handed[^1].Record(made.FormKey, "Weapon").ShouldNotBeNull();
        _ = Made(before);
        handed[^1].Record(made.FormKey, "Weapon").ShouldNotBeNull();

        weapons.RemoveAt(1);
        (created, _edits) = (new Dictionary<FormKey, IRecordContext>(), Array.Empty<AppliedEdit>().ToLookup(e => e.Edit.Target));
        handed[^1].Record(made.FormKey, "Weapon").ShouldBeNull();
    }

    [Fact]
    public void ARecordsRunIsKeptWhileItsEditsAreTheSameAndALayerReadingOtherRecordsRunsAgainWhenTheirEditsChange()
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

    [Fact]
    public void AnEditRunsAnotherRecordAgainOnlyFromTheFirstLayerWhatTheEditedRecordsChangeCanChangeOnIt()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        helmet.Name = "Helmet";
        var armors = new[] { _modlist.Context(_cuirass), _modlist.Context(helmet) };
        List<string> expanded = [];
        Layer Naming(string mark) => new(
            r =>
            {
                lock (expanded)
                {
                    expanded.Add($"{mark} {r.EditorId}");
                }
                return [new Edit(r.FormKey, new SetName(r.Name + mark))];
            },
            typeof(SetName));
        // reads armors to change form lists, as FLM does
        Layer Lists() => new(_ => [], typeof(AddToFormList)) { Reads = new HashSet<string> { "Armor" }, ReadsChange = new HashSet<string> { "FormList" } };
        var listsOnly = Chain(type => type == "Armor" ? armors : [], Lists(), Naming("!"));
        var namedFromLists = Chain(
            type => type == "Armor" ? armors : [], Lists(), Naming("!"),
            new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + "?"))], typeof(SetName)) { Reads = new HashSet<string> { "FormList" }, ReadsChange = new HashSet<string> { "Armor" } },
            Naming("#"));
        foreach (var armor in armors)
        {
            listsOnly.Effects(armor, 2, _edits);
            namedFromLists.Effects(armor, 4, _edits);
        }
        expanded.Clear();

        _edits = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Breastplate"))) }.ToLookup(e => e.Edit.Target);
        listsOnly.Effects(armors[1], 2, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Helmet!")]);
        expanded.ShouldBeEmpty();
        namedFromLists.Effects(armors[1], 4, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Helmet!"), new SetName("Helmet!?"), new SetName("Helmet!?#")]);
        expanded.ShouldBe(["# Helmet"]);
    }

    [Fact]
    public void ALayerReadingTheTypeItExpandsIsHandedTheRecordItExpandsWithoutRunningItThroughTheLayersBeforeAgain()
    {
        var plain = 0;
        IRuntimeRecords? records = null;
        var cuirass = _modlist.Context(_cuirass);
        var chain = Chain(
            type => type == "Armor" ? [cuirass] : [],
            new Layer(r =>
            {
                plain++;
                return [new Edit(r.FormKey, new SetName(r.Name + "!"))];
            }, typeof(SetName)),
            new Layer(r => [new Edit(r.FormKey, new SetName(string.Join(',', records!.All("Armor").Select(a => a.Name)) + "?"))], typeof(SetName))
            {
                Reads = new HashSet<string> { "Armor" },
                Connected = r => records = r,
            });

        chain.Effects(cuirass, 2, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Cuirass!"), new SetName("Cuirass!?")]);
        plain.ShouldBe(1);
    }

    [Fact]
    public async Task TwoRecordsExpandedAtOnceByALayerReadingEachOtherNeitherWaitsOnTheOther()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        helmet.Name = "Helmet";
        var armors = new[] { _modlist.Context(_cuirass), _modlist.Context(helmet) };
        using var both = new Barrier(2);
        IRuntimeRecords? records = null;
        var meeting = 0;
        var chain = Chain(
            type => type == "Armor" ? armors : [],
            new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + "!"))], typeof(SetName)),
            new Layer(
                r =>
                {
                    // each waits inside the layer until the other is there too, then reads the other
                    if (Volatile.Read(ref meeting) == 1)
                    {
                        both.SignalAndWait(TestContext.Current.CancellationToken);
                    }
                    return [new Edit(r.FormKey, new SetName(string.Join(',', records!.All("Armor").Select(a => a.Name))))];
                },
                typeof(SetName))
            {
                Reads = new HashSet<string> { "Armor" },
                Connected = r => records = r,
            });
        foreach (var armor in armors)
        {
            chain.Effects(armor, 1, _edits);
        }
        meeting = 1;

        var expanded = await Task.WhenAll(armors.Select(a => Task.Run(() => chain.Effects(a, 2, _edits), TestContext.Current.CancellationToken)))
            .WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken).ConfigureAwait(true);

        expanded.Select(e => e[^1].Edit.Change).ShouldBe([new SetName("Cuirass!,Helmet!"), new SetName("Cuirass!,Helmet!")]);
    }

    [Fact]
    public void ALayerIsNotRunOnARecordOfATypeItDoesNotGiveEditsTo()
    {
        var expanded = 0;
        var chain = Chain(new Layer(r =>
        {
            expanded++;
            return [new Edit(r.FormKey, new SetName("Named"))];
        }, typeof(SetName))
        { Types = new HashSet<string> { "Weapon" } });

        chain.Effects(_modlist.Context(_cuirass), 1, _edits).ShouldBeEmpty();
        chain.Effects(_modlist.Context(_sword), 1, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Named")]);
        expanded.ShouldBe(1);
    }

    [Fact]
    public void AReaderAfterALayerAChainReplacesKeepsWhatItDidWhileNoLayerReplacedCanChangeWhatItReads()
    {
        var reads = new List<string>();
        var cuirass = _modlist.Context(_cuirass);
        IRuntimeRecords? records = null;
        // names armors after the swords as the layers before leave them, as TNG reads armor addons
        var reader = new Layer(r =>
        {
            reads.Add(r.Name!);
            return [new Edit(r.FormKey, new SetName(r.Name + " of " + string.Join(',', records!.All("Weapon").Select(w => w.Name))))];
        }, typeof(SetName))
        { Reads = new HashSet<string> { "Weapon" }, ReadsChange = new HashSet<string> { "Armor" }, Types = new HashSet<string> { "Armor" }, Connected = r => records = r };
        // marks records of the types, and expands a record as the layer it replaces did
        Layer Marking(params string[] types) => new(r => [new Edit(r.FormKey, new SetName(r.Name + "!"))], typeof(SetName)) { Types = types.ToHashSet(), AsBefore = _ => true };
        RuntimeChain Replacing(RuntimeChain before, IRuntimeLayer first) =>
            new([first, reader], _modlist, path => $"Mod of {path}", type => type == "Weapon" ? [_modlist.Context(_sword)] : [], () => _edits, before: before);
        var first = Chain(Marking("Armor"), reader);
        var named = first.Effects(cuirass, 2, _edits);

        var armorsOnly = Replacing(first, Marking("Armor"));
        var kept = armorsOnly.Effects(cuirass, 2, _edits);
        var weapons = Replacing(armorsOnly, Marking("Armor", "Weapon"));
        var again = weapons.Effects(cuirass, 2, _edits);

        named.Select(e => e.Edit.Change).ShouldBe([new SetName("Cuirass!"), new SetName("Cuirass! of Sword")]);
        kept.Select(e => e.Edit.Change).ShouldBe(named.Select(e => e.Edit.Change));
        again.Select(e => e.Edit.Change).ShouldBe([new SetName("Cuirass!"), new SetName("Cuirass! of Sword!")]);
        reads.ShouldBe(["Cuirass!", "Cuirass!"]);
    }

    [Fact]
    public void AReaderReadingWhatAReaderAfterALayerAChainReplacesChangesRunsAgain()
    {
        var gem = _master.MiscItems.AddNew("Gem");
        gem.Name = "Gem";
        var (cuirass, sword, misc) = (_modlist.Context(_cuirass), _modlist.Context(_sword), _modlist.Context(gem));
        IRuntimeRecords? weapons = null;
        IRuntimeRecords? armors = null;
        // names armors after the swords, then misc items after the armors, as the layers before leave them
        var swords = new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + " of " + string.Join(',', weapons!.All("Weapon").Select(w => w.Name))))], typeof(SetName))
        { Reads = new HashSet<string> { "Weapon" }, ReadsChange = new HashSet<string> { "Armor" }, Types = new HashSet<string> { "Armor" }, Connected = r => weapons = r };
        var tallies = new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + " by " + string.Join(',', armors!.All("Armor").Select(a => a.Name))))], typeof(SetName))
        { Reads = new HashSet<string> { "Armor" }, ReadsChange = new HashSet<string> { "MiscItem" }, Types = new HashSet<string> { "MiscItem" }, Connected = r => armors = r };
        // marks weapons, and expands any other record as the layer it replaces did
        Layer Marking(string mark) =>
            new(r => [new Edit(r.FormKey, new SetName(r.Name + mark))], typeof(SetName)) { Types = new HashSet<string> { "Weapon" }, AsBefore = r => r.RecordType != "Weapon" };
        IReadOnlyList<IRecordContext> RecordsOf(string type) => type switch { "Weapon" => [sword], "Armor" => [cuirass], _ => [] };
        var first = new RuntimeChain([Marking("!"), swords, tallies], _modlist, path => $"Mod of {path}", RecordsOf, () => _edits);
        first.Effects(misc, 3, _edits);

        var replaced = new RuntimeChain([Marking("?"), swords, tallies], _modlist, path => $"Mod of {path}", RecordsOf, () => _edits, before: first);

        replaced.Effects(misc, 3, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Gem by Cuirass of Sword?")]);
    }

    [Fact]
    public void WhatALayerKeepsFromRecordsAnEarlierReaderChangesIsWorkedOutAgainOnceWhatTheEarlierOneReadsChanges()
    {
        var gem = _master.MiscItems.AddNew("Gem");
        gem.Name = "Gem";
        var (cuirass, sword, misc) = (_modlist.Context(_cuirass), _modlist.Context(_sword), _modlist.Context(gem));
        IRuntimeRecords? weapons = null;
        IRuntimeRecords? armors = null;
        (long Version, string Names)? kept = null;
        // names armors after the swords, as FLM reads armors to change form lists
        var swords = new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + " of " + string.Join(',', weapons!.All("Weapon").Select(w => w.Name))))], typeof(SetName))
        { Reads = new HashSet<string> { "Weapon" }, ReadsChange = new HashSet<string> { "Armor" }, Types = new HashSet<string> { "Armor" }, Connected = r => weapons = r };
        // names misc items after the armors, keeping the names while the armors' version holds, as SPID keeps what it reads of form lists
        var tallies = new Layer(r =>
        {
            if (kept is not { } known || known.Version != armors!.Version)
            {
                kept = known = (armors!.Version, string.Join(',', armors.All("Armor").Select(a => a.Name)));
            }
            return [new Edit(r.FormKey, new SetName(r.Name + " by " + known.Names))];
        }, typeof(SetName))
        { Reads = new HashSet<string> { "Armor" }, ReadsChange = new HashSet<string> { "MiscItem" }, Types = new HashSet<string> { "MiscItem" }, Connected = r => armors = r };
        var chain = Chain(type => type switch { "Weapon" => [sword], "Armor" => [cuirass], _ => [] }, swords, tallies);
        chain.Effects(misc, 2, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Gem by Cuirass of Sword")]);
        var unread = armors!.Version;

        _edits = new[] { AppliedEdit.Manual(new Edit(_sword.FormKey, new SetName("Blade"))) }.ToLookup(e => e.Edit.Target);

        armors.Version.ShouldNotBe(unread);

        chain.Effects(misc, 2, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Gem by Cuirass of Blade")]);
        var version = armors!.Version;
        _edits = new[] { AppliedEdit.Manual(new Edit(_sword.FormKey, new SetName("Blade"))), AppliedEdit.Manual(new Edit(gem.FormKey, new SetName("Ruby"))) }
            .ToLookup(e => e.Edit.Target);
        armors.Version.ShouldBe(version);
    }

    [Fact]
    public async Task ARecordAskedForAtOnceAfterAChangeIsTakenBackIsHandedAsTheOneObjectItWasBefore()
    {
        var chain = Chain(new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + "!"))], typeof(SetName)));
        var cuirass = _modlist.Context(_cuirass);
        ILookup<FormKey, AppliedEdit> Named(string name) => new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName(name))) }.ToLookup(e => e.Edit.Target);
        _edits = Named("Plate");
        var before = chain.Effective(cuirass, 1, _edits);
        for (var round = 0; round < 200; round++)
        {
            _edits = Named("Mail");
            chain.Effective(cuirass, 1, _edits);
            var undone = _edits = Named("Plate");
            using var start = new Barrier(8);
            var handed = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
            {
                start.SignalAndWait(TestContext.Current.CancellationToken);
                return chain.Effective(cuirass, 1, undone);
            }, TestContext.Current.CancellationToken)));

            handed.ShouldAllBe(h => ReferenceEquals(h, before), $"round {round}");
        }
    }

    [Fact]
    public void ARecordTheProjectCreatesIsFoundByAReaderLookingItUpForOtherEditsThanTheCurrentOnes()
    {
        var made = _master.Armors.AddNew("Made");
        made.Name = "Made";
        var cuirass = _modlist.Context(_cuirass);
        IReadOnlyDictionary<FormKey, IRecordContext>? created = null;
        IRuntimeRecords? records = null;
        // names weapons after the armor the project creates, as a framework looks up a form its rule names
        var reader = new Layer(r => [new Edit(r.FormKey, new SetName($"{r.Name} of {records!.Record(made.FormKey, "Armor")?.Name ?? "nothing"}"))], typeof(SetName))
        { Reads = new HashSet<string> { "Armor" }, ReadsChange = new HashSet<string> { "Weapon" }, Types = new HashSet<string> { "Weapon" }, Connected = r => records = r };
        var chain = new RuntimeChain(
            [reader], _modlist, path => $"Mod of {path}", type => type == "Armor" ? [cuirass, .. created?.Values ?? []] : [], () => _edits, created: () => created);
        chain.Effects(_modlist.Context(_sword), 1, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Sword of nothing")]);

        created = new Dictionary<FormKey, IRecordContext> { [made.FormKey] = _modlist.Context(made) };
        var below = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Plate"))) }.ToLookup(e => e.Edit.Target);

        chain.Effects(_modlist.Context(_sword), 1, below).Select(e => e.Edit.Change).ShouldBe([new SetName("Sword of Made")]);
    }

    [Fact]
    public void ARecordsRunHoldsNoEditsOfEveryRecordItWasRunWith()
    {
        var chain = Chain(new Layer(r => [new Edit(r.FormKey, new SetName(r.Name + "!"))], typeof(SetName)));
        var old = Ran(chain);
        _edits = new[] { AppliedEdit.Manual(new Edit(_sword.FormKey, new SetName("Blade"))) }.ToLookup(e => e.Edit.Target);

        chain.Effects(_modlist.Context(_sword), 1, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Blade!")]);
        GC.Collect();
        GC.WaitForPendingFinalizers();

        old.TryGetTarget(out _).ShouldBeFalse();
        chain.Effects(_modlist.Context(_cuirass), 1, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Cuirass!")]);
    }

    // the cuirass run with Edits of its own, and those Edits of every record let go of here
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private WeakReference<ILookup<FormKey, AppliedEdit>> Ran(RuntimeChain chain)
    {
        var edits = new[] { AppliedEdit.Manual(new Edit(_cuirass.FormKey, new SetName("Plate"))) }.ToLookup(e => e.Edit.Target);
        _edits = edits;
        chain.Effects(_modlist.Context(_cuirass), 1, edits);
        return new(edits);
    }

    [Fact]
    public void ALaterLayerIsHandedWhatEarlierOnesMayDoBesidesWhatTheyDo()
    {
        List<(string? Name, string? Possible)> handed = [];
        Layer Seeing() => new(r =>
        {
            handed.Add((r.Name, r.Possible?.Name));
            return [];
        });
        var rolling = new Layer(r => [new Edit(r.FormKey, new SetName("Sure"))], typeof(SetName)) { Rolled = r => [new Edit(r.FormKey, new SetName("Sure")), new Edit(r.FormKey, new SetName("Lucky"))] };
        var after = new Layer(r => [new Edit(r.FormKey, new SetField(RecordField.Weight, 3))], typeof(SetField));
        var chain = Chain(Seeing(), rolling, after, Seeing());
        var context = _modlist.Context(_cuirass);

        chain.Effects(context, 4, _edits).Select(e => e.Edit.Change).ShouldBe([new SetName("Sure"), new SetField(RecordField.Weight, 3)]);

        handed.ShouldBe([(context.Name, null), ("Sure", "Lucky")]);
        var possible = chain.Effective(context, 4, _edits).Possible.ShouldNotBeNull();
        (possible.Name, possible.Field(RecordField.Weight)).ShouldBe(("Lucky", 3));
        chain.Rolling(context, _edits).ShouldBe(["layer"]);
    }

    private RuntimeChain Chain(params IRuntimeLayer[] layers) => Chain(type => type == "Weapon" ? [_modlist.Context(_sword)] : [], layers);

    private RuntimeChain Chain(Func<string, IReadOnlyList<IRecordContext>> recordsOf, params IRuntimeLayer[] layers) =>
        new(layers, _modlist, path => $"Mod of {path}", recordsOf, () => _edits);

    private sealed class Layer(Func<IRecordContext, IEnumerable<Edit>> expand, params Type[] changes) : IRuntimeLayer
    {
        public IReadOnlySet<string>? Reads { get; init; }

        public IReadOnlySet<string>? ReadsChange { get; init; }

        public IReadOnlySet<string>? Types { get; init; }

        public Func<IRecordContext, bool>? AsBefore { get; init; }

        public Func<IRecordContext, IReadOnlyList<Edit>>? Rolled { get; init; }

        public Action<IRuntimeRecords>? Connected { get; init; }

        public RuntimeLayerInfo Info => new("layer", changes.ToHashSet(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "layer.dll"), Reads: Reads, ReadsChange: ReadsChange, Types: Types);

        public IReadOnlyList<UnreadLines> Problems => [];

        public void Connect(IRuntimeRecords records) => Connected?.Invoke(records);

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => expand(record).Select(e => new RuntimeEdit(e, Line));

        public RuntimeOutcome Outcome(IRecordContext record) => new([.. Expand(record)], Rolled?.Invoke(record));

        public bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, RuntimeOutcome expanded) => AsBefore?.Invoke(record) ?? false;
    }
}
