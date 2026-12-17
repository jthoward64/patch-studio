// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Synthesis.Json;
using PatchStudio.Synthesis.Settings;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>A patcher's settings type read into a tree, and the tree written back.</summary>
public sealed class SettingsTreeTests
{
    private static readonly SettingsReader Reader = new();

    [Fact]
    public void AnUneditedTreeWritesBackWhatItReadHiddenReadOnlyAndUnknownMembersIncluded()
    {
        var settings = new Everything
        {
            On = true,
            Small = -5,
            Big = ulong.MaxValue,
            Long = long.MinValue,
            Scale = 0.1f,
            Reach = float.MaxValue,
            Never = double.NaN,
            Exact = 0.1234567890123456789012345m,
            Maybe = 4,
            Text = "2026-12-16T00:00:00 \"ünï\"",
            Mood = Mood.Grim,
            Hidden = 7,
            Renamed = 8,
            When = new DateTime(2026, 12, 16, 1, 2, 3, DateTimeKind.Utc),
            Oddly = Mood.Grim,
            Nested = new Inner { Depth = 3 },
        };
        var json = Reader.Write(settings);

        var tree = Read<Everything>(json);
        Visit(tree);

        JsonNode.DeepEquals(JsonNode.Parse(SettingsTree.Write(tree)), JsonNode.Parse(json)).ShouldBeTrue(SettingsTree.Write(tree));
        var back = (Everything)Reader.Read(typeof(Everything), SettingsTree.Write(tree));
        Reader.Write(back).ShouldBe(json);
        (back.Exact, back.Big, back.Long, back.Reach).ShouldBe((settings.Exact, settings.Big, settings.Long, settings.Reach));
    }

    [Fact]
    public void EachMemberTakesWhatItsTypeDoesUnderItsJsonNameLabelledAndOrderedAsThePatcherSays()
    {
        var group = Reader.Describe(typeof(Everything)).ShouldBeOfType<GroupType>();
        var members = group.Members.ToDictionary(m => m.Name);

        group.Members.Take(2).Select(m => m.Name).ShouldBe(["First", "Second"]);
        members.Keys.ShouldNotContain("Hidden");
        members.Keys.ShouldNotContain("Skipped");
        members.Keys.ShouldNotContain("Fixed");
        members["Renamed"].Key.ShouldBe("other_name");
        (members["Mood"].Label, members["Mood"].Description).ShouldBe(("How it feels", "Pick one\nIt matters"));
        (members["Scale"].Label, members["Scale"].Description).ShouldBe(("Size", "How large"));
        members["Text"].Label.ShouldBeNull();
        members["On"].Type.ShouldBeOfType<ToggleType>();
        members["Text"].Type.ShouldBeOfType<TextType>();
        members["Mood"].Type.ShouldBeOfType<ChoiceType>().Choices.ShouldBe(["Merry", "very grim"]);
        members["Nested"].Type.ShouldBeOfType<GroupType>().Members.ShouldHaveSingleItem().Default!.ToJsonString().ShouldBe("1");
        members["When"].Type.ShouldBeOfType<RawType>();
        members["Oddly"].Type.ShouldBeOfType<RawType>();
        members["Perhaps"].Type.ShouldBeOfType<RawType>();
        Number("Small").ShouldBe((true, false, sbyte.MinValue, sbyte.MaxValue));
        Number("Big").ShouldBe((true, false, 0, ulong.MaxValue));
        Number("Long").ShouldBe((true, false, long.MinValue, long.MaxValue));
        Number("Maybe").ShouldBe((true, true, int.MinValue, int.MaxValue));
        Number("Scale").ShouldBe((false, false, decimal.MinValue, decimal.MaxValue));

        (bool, bool, decimal, decimal) Number(string name) => members[name].Type is NumberType n ? (n.Whole, n.Nullable, n.Minimum, n.Maximum) : default;
    }

    [Fact]
    public void ChangedMembersReachThePatchersObjectAndTheRestStay()
    {
        var tree = (GroupNode)Read<Everything>(Reader.Write(new Everything { Hidden = 7 }));

        Set(tree, "On", JsonValue.Create(true));
        Set(tree, "Big", Type(tree, "Big").Write(ulong.MaxValue));
        Set(tree, "Long", Type(tree, "Long").Write(long.MinValue + 1));
        Set(tree, "Scale", Type(tree, "Scale").Write(0.3m));
        Set(tree, "Renamed", Type(tree, "Renamed").Write(12));
        Set(tree, "Mood", JsonValue.Create("very grim"));
        Set((GroupNode)Node(tree, "Nested"), "Depth", JsonValue.Create(9));

        var back = (Everything)Reader.Read(typeof(Everything), SettingsTree.Write(tree));
        (back.On, back.Big, back.Long, back.Scale, back.Renamed, back.Mood, back.Nested.Depth, back.Hidden)
            .ShouldBe((true, ulong.MaxValue, long.MinValue + 1, 0.3f, 12, Mood.Grim, 9, 7));
    }

    [Fact]
    public void ANumberADecimalDoesNotHoldReadsAsNone()
    {
        var real = new NumberType(TypeCode.Single, false);

        real.Read(JsonNode.Parse("0.1")).ShouldBe(0.1m);
        real.Read(JsonNode.Parse("3.4028235E+38")).ShouldBeNull();
        real.Read(JsonNode.Parse("1E-40")).ShouldBeNull();
        real.Read(JsonNode.Parse("\"NaN\"")).ShouldBeNull();
        NumberType.Text(JsonNode.Parse("3.4028235E+38")).ShouldBe("3.4028235E+38");
    }

    [Fact]
    public void AnEmptyObjectOfATypeHoldingItselfStaysNullUntilSomethingInItChanges()
    {
        var tree = (GroupNode)Read<Branch>(Reader.Write(new Branch()));
        var next = (GroupNode)Node(tree, "Next");
        var after = (GroupNode)Node(next, "Next");

        next.Held.ShouldBeFalse();
        after.Members.Count.ShouldBe(2);
        ((Branch)Reader.Read(typeof(Branch), SettingsTree.Write(tree))).Next.ShouldBeNull();

        Set(after, "Leaf", JsonValue.Create("oak"));
        ((Branch)Reader.Read(typeof(Branch), SettingsTree.Write(tree))).Next!.Next!.Leaf.ShouldBe("oak");
    }

    [Fact]
    public void AListThePatcherStartsWithReadsBackAsItWasSavedRatherThanAddedToTheDefaults()
    {
        var json = Reader.Write(new Listed());

        Reader.Write(Reader.Read(typeof(Listed), json)).ShouldBe(json);
        ((Listed)Reader.Read(typeof(Listed), """{ "Names": [] }""")).Names.ShouldBeEmpty();
    }

    [Fact]
    public void ListsAndDictionariesTakeWhatTheirEntriesDoAndTheRestStayJson()
    {
        var members = Reader.Describe(typeof(Collected)).ShouldBeOfType<GroupType>().Members.ToDictionary(m => m.Name, m => m.Type);

        members["Names"].ShouldBeOfType<ListType>().Item.ShouldBeOfType<TextType>();
        members["Counts"].ShouldBeOfType<ListType>().Item.ShouldBeOfType<NumberType>();
        members["Inners"].ShouldBeOfType<ListType>().Item.ShouldBeOfType<GroupType>();
        members["Rules"].ShouldBeOfType<ListType>().Item.ShouldBeOfType<GroupType>().NamedBy.ShouldBe(["Called"]);
        (members["Names"] is ListType { Keyed: true }, members["Named"] is ListType { Keyed: true }).ShouldBe((false, true));
        members["Weights"].ShouldBeOfType<GroupType>().Members.Select(m => m.Key).ShouldBe(["Merry", "very grim"]);
        members["Numbered"].ShouldBeOfType<RawType>();
        members["Dates"].ShouldBeOfType<RawType>();
    }

    [Fact]
    public void AnUneditedListOrDictionaryWritesBackWhatItReadNullAndMissingKeysIncluded()
    {
        var json = Reader.Write(new Collected { Inners = [new(), new() { Depth = 4 }], Named = new() { ["a"] = new() } });
        var tree = Read<Collected>(json);
        Visit(tree);

        JsonNode.DeepEquals(JsonNode.Parse(SettingsTree.Write(tree)), JsonNode.Parse(json)).ShouldBeTrue(SettingsTree.Write(tree));
        ((Collected)Reader.Read(typeof(Collected), SettingsTree.Write(tree))).Rules.ShouldBeNull();
    }

    [Fact]
    public void EntriesAddedMovedAndRemovedReachThePatchersObject()
    {
        var tree = (GroupNode)Read<Collected>(Reader.Write(new Collected()));
        var names = (ListNode)Node(tree, "Names");
        names.Items = [Filled(names, "two"), .. names.Items];
        var counts = (ListNode)Node(tree, "Counts");
        counts.Items = [];
        var rules = (ListNode)Node(tree, "Rules");
        var rule = rules.New();
        var group = (GroupNode)rule.Setting;
        group.Name.ShouldBeNull();
        Set(group, "Note", JsonValue.Create("a note"));
        group.Name.ShouldBeNull();
        Set(group, "Called", JsonValue.Create("First"));
        group.Name.ShouldBe("First");
        var steps = (ListNode)Node(group, "Steps");
        steps.Items = [Filled(steps, 5), Filled(steps, 6)];
        rules.Items = [rule];
        Set((GroupNode)Node(tree, "Weights"), "Merry", JsonValue.Create(0.5f));
        var named = (ListNode)Node(tree, "Named");
        var (a, b) = (named.New(), named.New());
        (a.Key, b.Key) = ("a", "a");
        Set((GroupNode)b.Setting, "Depth", JsonValue.Create(8));
        named.Items = [a, b];
        tree.Repeated().ShouldBe(["a"]);
        b.Key = "b";
        tree.Repeated().ShouldBeEmpty();

        var back = (Collected)Reader.Read(typeof(Collected), SettingsTree.Write(tree));

        back.Names.ShouldBe(["two", "one"]);
        back.Counts.ShouldBeEmpty();
        var made = back.Rules.ShouldNotBeNull().ShouldHaveSingleItem();
        (made.Called, made.Note).ShouldBe(("First", "a note"));
        made.Steps.ShouldBe([5, 6]);
        back.Weights.ShouldBe(new Dictionary<Mood, float> { [Mood.Merry] = 0.5f, [Mood.Grim] = 2 }, ignoreOrder: true);
        back.Named.ToDictionary(n => n.Key, n => n.Value.Depth).ShouldBe(new Dictionary<string, int> { ["a"] = 1, ["b"] = 8 }, ignoreOrder: true);
        back.Numbered[4].ShouldBe("four");
    }

    [Fact]
    public void RecordsAndPluginsReadUnsetAndSetAndReachThePatchersObject()
    {
        var group = Reader.Describe(typeof(Linked)).ShouldBeOfType<GroupType>();
        var types = group.Members.ToDictionary(m => m.Name, m => m.Type);
        Takes("Form").ShouldBe(typeof(IMajorRecordGetter));
        Takes("Maybe").ShouldBe(typeof(IMajorRecordGetter));
        Takes("Keyword").ShouldBe(typeof(IKeywordGetter));
        Takes("Item").ShouldBe(typeof(IItemGetter));
        types["Races"].ShouldBeOfType<ListType>().Item.ShouldBeOfType<LinkType>().Takes.ShouldBe(typeof(IRaceGetter));
        types["Any"].ShouldBeOfType<RawType>();
        types["Other"].ShouldBeOfType<PluginType>();
        types["Plugins"].ShouldBeOfType<ListType>().Item.ShouldBeOfType<PluginType>();

        var json = Reader.Write(new Linked());
        var tree = (GroupNode)Read<Linked>(json);
        Visit(tree);
        JsonNode.DeepEquals(JsonNode.Parse(SettingsTree.Write(tree)), JsonNode.Parse(json)).ShouldBeTrue();
        var unset = (Linked)Reader.Read(typeof(Linked), json);
        (unset.Form, unset.Maybe, unset.Keyword.FormKey, unset.Plugin, unset.Other).ShouldBe((FormKey.Null, null, FormKey.Null, ModKey.Null, null));
        foreach (var name in new[] { "Form", "Maybe", "Keyword", "Item" })
        {
            LinkType.Text(((ValueNode)Node(tree, name)).Value).ShouldBeEmpty();
            Set(tree, name, JsonValue.Create("012E46:Gone.esp"));
        }
        Set(tree, "Plugin", JsonValue.Create("Gone.esp"));
        var races = (ListNode)Node(tree, "Races");
        races.Items = [Filled(races, "013746:Skyrim.esm"), races.New()];
        var plugins = (ListNode)Node(tree, "Plugins");
        plugins.Items = [Filled(plugins, "Other.esl")];

        var back = (Linked)Reader.Read(typeof(Linked), SettingsTree.Write(tree));
        var gone = FormKey.Factory("012E46:Gone.esp");
        (back.Form, back.Maybe, back.Keyword.FormKey, back.Item.FormKey, back.Plugin).ShouldBe((gone, gone, gone, gone, gone.ModKey));
        back.Races.Select(r => r.FormKey).ShouldBe([FormKey.Factory("013746:Skyrim.esm"), FormKey.Null]);
        back.Plugins.ShouldBe([ModKey.FromFileName("Other.esl")]);
        LinkType.Text(JsonNode.Parse(Reader.Write(back))!["Keyword"]).ShouldBe("012E46:Gone.esp");

        Type Takes(string name) => types[name].ShouldBeOfType<LinkType>().Takes;
    }

    [Fact]
    public void TextThatIsNotTheSettingsSaysSo()
    {
        Should.Throw<SettingsFormatException>(() => Reader.Read(typeof(Everything), "{"));
        Should.Throw<SettingsFormatException>(() => Reader.Read(typeof(Everything), """{ "Small": 4000 }"""));
        Reader.Write(new Linked()).ShouldContain("Null");
        Should.Throw<SettingsFormatException>(() => Reader.Read(typeof(Linked), """{ "Form": "nonsense" }"""));
    }

    private static SettingNode Read<T>(string json) => SettingsTree.Read(Reader.Describe(typeof(T)), json);

    private static SettingNode Node(GroupNode group, string name) => group.Members.Single(m => m.Member.Name == name);

    private static NumberType Type(GroupNode group, string name) => (NumberType)Node(group, name).Member.Type;

    private static void Set(GroupNode group, string name, JsonNode? value) => ((ValueNode)Node(group, name)).Value = value;

    private static ListItem Filled(ListNode list, JsonNode value)
    {
        var item = list.New();
        ((ValueNode)item.Setting).Value = value;
        return item;
    }

    // opens every group, so each member is written rather than the JSON it came from
    private static void Visit(SettingNode node)
    {
        foreach (var member in node is ListNode list ? list.Items.Select(i => i.Setting) : (node as GroupNode)?.Members ?? [])
        {
            Visit(member);
        }
    }
}
