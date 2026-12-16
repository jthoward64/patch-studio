// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Flm;

public sealed class FlmCollectionTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AddsTheRecordsOfEveryScannedTypeACollectionMatchesWithFlmsQuirks()
    {
        var a = _master.Keywords.AddNew("KwA");
        var b = _master.Keywords.AddNew("KwB");
        var onlyA = Armor("OnlyA", a);
        var both = Armor("Both", a, b);
        var bare = Armor("Bare");
        var onlyB = Armor("OnlyB", b);
        var sword = _master.Weapons.AddNew("Sword");
        sword.Keywords = [a.ToLink()];
        var spell = _master.Spells.AddNew("Flames");
        spell.Keywords = [a.ToLink()];
        var lists = Enumerable.Range(1, 6).Select(i => _master.FormLists.AddNew($"L{i}")).ToArray();
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = """
            Collection = OnlyA|Armor|KwA,-KwB
            Collection = NotB|armor|-KwB
            Collection = Spells|spell|KwA
            Collection = Broken|weapon|KwA,0x999~Skyrim.esm
            Collection = Filtered|weapon|KwB|+Missing.esp
            Collection = Kid|armor|KidMade
            FormList = L1|#OnlyA
            FormList = L2|#NotB
            FormList = L3|#Spells
            FormList = L4|#Filtered
            FormList = L5|#Broken
            FormList = L6|#Kid
            """;
        var records = new Records(modlist, [onlyA, both, bare, onlyB, sword, spell]);
        records.Edits[onlyB.FormKey] = [new Edit(onlyB.FormKey, new AddKeyword(new RuntimeKeyword("KidMade")))];
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Info.Reads.ShouldBe(["Armor", "Spell", "Weapon", "FormList"], ignoreOrder: true);
        layer.Info.Stage.After.ShouldBe("po3_KeywordItemDistributor.dll");
        layer.Connect(records);
        IEnumerable<FormKey> Added(FormList list) => layer.ExpandDeclared(modlist.Context(list)).Select(e => ((AddToFormList)e.Change).Item);

        // weapons are not scanned: the only weapon collection with a met filter names a form that is no keyword
        Added(lists[0]).ShouldBe([onlyA.FormKey, spell.FormKey]);
        Added(lists[1]).ShouldBe([onlyA.FormKey, spell.FormKey]);
        Added(lists[2]).ShouldBe([onlyA.FormKey, both.FormKey, spell.FormKey]);
        Added(lists[3]).ShouldBe([both.FormKey, onlyB.FormKey]);
        Added(lists[4]).ShouldBeEmpty();
        Added(lists[5]).ShouldBe([onlyB.FormKey]);
        layer.Expand(modlist.Context(lists[5])).Single().Source.ShouldBe(new RuleSource("A_FLM.ini", 12));
        records.Reported.ShouldNotBeEmpty();
        records.Reported[0].ShouldNotBeNull().What.ShouldBe("Working out FormList Manipulator collections");
        records.Reported[0]!.Timed.ShouldBeTrue();
        records.Reported[^1].ShouldBeNull();

        records.Edits[bare.FormKey] = [new Edit(bare.FormKey, new AddKeyword(new RuntimeKeyword("KidMade")))];
        Added(lists[5]).ShouldBe([onlyB.FormKey]);
        records.Version++;
        Added(lists[5]).ShouldBe([bare.FormKey, onlyB.FormKey]);
    }

    [Fact]
    public void WritesCollectionsRuntimeIdsAndModEventsSoReadingTheFileBackAddsTheSameForms()
    {
        var a = _master.Keywords.AddNew("KwA");
        var b = _master.Keywords.AddNew("KwB");
        var onlyA = Armor("OnlyA", a);
        var both = Armor("Both", a, b);
        var plain = Armor("Plain");
        var list = _master.FormLists.AddNew("PS_List");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        var writer = BuiltPatchers.Open("flm", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new(list.FormKey, new AddToFormList(plain.FormKey)),
            new(list.FormKey, new FrameworkAction("flm", "Collection", "C|armor|KwA,-KwB")),
            new(list.FormKey, new FrameworkAction("flm", "Collection", "C|weapon|KwB")),
            new(list.FormKey, new FrameworkAction("flm", "RuntimeId", "0x05012345")),
            new(list.FormKey, new FrameworkAction("flm", "ModEvent", $"Ready|0x{plain.FormKey.ID:X}~Skyrim.esm")),
        ];
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[list.FormKey]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        var target = $"0x{list.FormKey.ID:X}~Skyrim.esm";
        output.Lines("Out_FLM.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            "Collection = C|armor|KwA,-KwB",
            "Collection = C_2|weapon|KwB",
            $"FormList = {target}|#C, #C_2, 0x05012345, 0x{plain.FormKey.ID:X}~Skyrim.esm",
            $"ModEvent = Ready|{target}|0x{plain.FormKey.ID:X}~Skyrim.esm",
        ]);
        var reread = new TestModlist(GameRelease.SkyrimSE, _master);
        reread.Files["Out_FLM.ini"] = File.ReadAllText(Path.Combine(output.Root, "Out_FLM.ini"));
        var layer = BuiltPatchers.Open("flm", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new Records(reread, [onlyA, both, plain]));
        // C_2 is matched against the armor C has FLM scan, as every collection is matched against every scanned type
        layer.ExpandDeclared(reread.Context(list)).Select(e => ((AddToFormList)e.Change).Item)
            .ShouldBe([onlyA.FormKey, both.FormKey, plain.FormKey], ignoreOrder: true);
        layer.Problems.Count.ShouldBe(2);
    }

    [Fact]
    public void EveryRecordTypeACollectionScansIsOneSkyrimHas()
    {
        string[] formTypes =
        [
            "armor", "weapon", "ammo", "magiceffect", "alchemyitem", "scroll", "location", "ingredient", "book", "misc", "key", "soulgem", "activator",
            "flora", "furniture", "race", "talkingactivator", "enchantment", "npc", "spell",
        ];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_FLM.ini"] = string.Join('\n', formTypes.Select(t => $"Collection = {t}|{t}|KwA"));

        var reads = BuiltPatchers.Open("flm", modlist).RuntimeLayers.Single().Info.Reads.ShouldNotBeNull();

        reads.Count.ShouldBe(20);
        reads.ShouldContain("FormList");
        reads.Except(Core.Records.RecordKinds.For(GameRelease.SkyrimSE).Select(k => k.Name)).ShouldBeEmpty();
    }

    private Armor Armor(string editorId, params Keyword[] keywords)
    {
        var armor = _master.Armors.AddNew(editorId);
        armor.Keywords = [.. keywords.Select(k => k.ToLink())];
        return armor;
    }

    // records as the frameworks before FLM leave them: the plugins' with the Edits given
    [Fact]
    public void AFrameworkOpenedAgainWithTheSameCollectionsMatchesNoRecordItMatchedBefore()
    {
        var a = _master.Keywords.AddNew("KwA");
        var onlyA = Armor("OnlyA", a);
        var bare = Armor("Bare");
        var sword = _master.Weapons.AddNew("Sword");
        var list = _master.FormLists.AddNew("L1");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        const string Lines = "Collection = OnlyA|Armor|KwA\nFormList = L1|#OnlyA";
        modlist.Files["A_FLM.ini"] = Lines;
        var records = new Stable(modlist, [onlyA, bare]);
        IRuntimeLayer Opened()
        {
            var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();
            layer.Connect(records);
            return layer;
        }
        var first = Opened();
        first.ExpandDeclared(modlist.Context(list)).Select(e => ((AddToFormList)e.Change).Item).ShouldBe([onlyA.FormKey]);
        var read = records.KeywordReads;

        modlist.Files["A_FLM.ini"] = $"{Lines}\nFormList = L1|0x{sword.FormKey.ID:X}~Skyrim.esm";
        var second = Opened();

        second.ExpandDeclared(modlist.Context(list)).Select(e => ((AddToFormList)e.Change).Item).ShouldBe([onlyA.FormKey, sword.FormKey]);
        records.KeywordReads.ShouldBe(read);
        read.ShouldBeGreaterThan(0);
        GC.KeepAlive(first);
    }

    [Fact]
    public void RecordsHandedAgainAsNewObjectsWithTheKeywordsTheyHadAreNotMatchedAgain()
    {
        var a = _master.Keywords.AddNew("KwA");
        var onlyA = Armor("OnlyA", a);
        var bare = Armor("Bare");
        var list = _master.FormLists.AddNew("L1");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = "Collection = OnlyA|Armor|KwA\nFormList = L1|#OnlyA";
        var first = new Stable(modlist, [onlyA, bare]);
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(first);
        layer.ExpandDeclared(modlist.Context(list)).Select(e => ((AddToFormList)e.Change).Item).ShouldBe([onlyA.FormKey]);

        // as a chain made again after an edit hands every record as a new object
        var again = new Stable(modlist, [onlyA, bare]) { Version = 1 };
        layer.Connect(again);

        layer.ExpandDeclared(modlist.Context(list)).Select(e => ((AddToFormList)e.Change).Item).ShouldBe([onlyA.FormKey]);
        again.KeywordReads.ShouldBe(0);
        first.KeywordReads.ShouldBeGreaterThan(0);
    }

    // the same record objects every time, as the host hands them while nothing changes them, counting reads of their keywords
    private sealed class Stable(TestModlist modlist, IReadOnlyList<IMajorRecordGetter> records) : IRuntimeRecords
    {
        private readonly Dictionary<string, IReadOnlyList<IRecordContext>> _all = [];
        private int _reads;

        public int KeywordReads => _reads;

        public long Version { get; init; }

        public IProgress<RuntimeWork?> Progress { get; } = new Progress<RuntimeWork?>();

        public IReadOnlyList<IRecordContext> All(string recordType)
        {
            if (!_all.TryGetValue(recordType, out var listed))
            {
                _all[recordType] = listed = [.. records.Where(r => r.GetType().Name == recordType).Select(r => Counting.Of(modlist.Context(r), () => Interlocked.Increment(ref _reads)))];
            }
            return listed;
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "DispatchProxy.Create makes it by reflection")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1852", Justification = "DispatchProxy derives the proxy from it, so it cannot be sealed")]
    internal class Counting : System.Reflection.DispatchProxy
    {
        private IRecordContext _record = null!;
        private Action _read = null!;

        public static IRecordContext Of(IRecordContext record, Action read)
        {
            var proxy = Create<IRecordContext, Counting>();
            ((Counting)(object)proxy)._record = record;
            ((Counting)(object)proxy)._read = read;
            return proxy;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name is "get_Keywords" or "HasKeyword")
            {
                _read();
            }
            return targetMethod.Invoke(_record, args);
        }
    }

    private sealed class Records(TestModlist modlist, IReadOnlyList<IMajorRecordGetter> records) : IRuntimeRecords
    {
        public Dictionary<FormKey, IReadOnlyList<Edit>> Edits { get; } = [];

        public long Version { get; set; }

        public List<RuntimeWork?> Reported { get; } = [];

        public IProgress<RuntimeWork?> Progress => new Told(Reported);

        public IReadOnlyList<IRecordContext> All(string recordType) =>
            [.. records.Where(r => r.GetType().Name == recordType).Select(r => EffectiveContext.Of(modlist.Context(r), Edits.GetValueOrDefault(r.FormKey, []), modlist))];

        // reports at once, on the reporting thread
        private sealed class Told(List<RuntimeWork?> reported) : IProgress<RuntimeWork?>
        {
            public void Report(RuntimeWork? value) => reported.Add(value);
        }
    }
}
