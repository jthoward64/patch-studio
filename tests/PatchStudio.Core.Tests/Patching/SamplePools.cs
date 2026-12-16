// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>Small pools of keywords, forms and values, and changes of every kind drawn from them.</summary>
/// <param name="keywords">Loaded keywords.</param>
/// <param name="editorIds">Their editor IDs, in the same order.</param>
internal sealed class SamplePools(IReadOnlyList<FormKey> keywords, IReadOnlyList<string> editorIds)
{
    private static readonly ModKey Other = ModKey.FromFileName("Pooled.esp");

    public IReadOnlyList<FormKey> Keywords => keywords;

    public IReadOnlyList<FormKey> Forms { get; } = [.. Enumerable.Range(1, 5).Select(i => new FormKey(Other, (uint)(0x800 + i)))];

    // a runtime keyword named as a loaded one is, and two no plugin defines
    public IReadOnlyList<string> EditorIds => [.. editorIds, "RuntimeOnly", "AlsoRuntime"];

    public FormKey Form(Lcg random) => Forms[random.Next(Forms.Count)];

    public KeywordRef Keyword(Lcg random) => random.Next(3) == 0
        ? new RuntimeKeyword(EditorIds[random.Next(EditorIds.Count)])
        : new KeywordForm(keywords[random.Next(keywords.Count)]);

    // a form a link, a list or a keyword may hold
    private FormKey Linked(Lcg random) => random.Next(3) == 0 ? keywords[random.Next(keywords.Count)] : Form(random);

    public ObjectModProperty Property(Lcg random) => random.Next(3) switch
    {
        0 => new ObjectModProperty("Keywords", ObjectModValueType.FormInt, ObjectModFunction.Add, Form: keywords[random.Next(keywords.Count)]),
        1 => new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, Form: Form(random)),
        _ => new ObjectModProperty("Damage", random.Next(2) == 0 ? ObjectModValueType.Number : ObjectModValueType.FormFloat, ObjectModFunction.Add, random.Next(5), Form: Form(random)),
    };

    public RecordCondition Condition(Lcg random) =>
        new("GetGlobalValue", random.Next(2) == 0 ? Form(random) : null, "EqualTo", random.Next(3), random.Next(3) == 0 ? Form(random) : null);

    private int _lastDraws;

    public Change Change(Lcg random) => random.Next(41) switch
    {
        0 => new AddKeyword(Keyword(random)),
        1 => new RemoveKeyword(Keyword(random)),
        2 => new SetName(random.Next(2) == 0 ? "Steel Helmet" : "Iron Helmet"),
        3 => new AddNameTag(random.Next(2) == 0 ? NameTagPosition.Prefix : NameTagPosition.Suffix, $"[{random.Next(3)}]"),
        4 => new SetDescription($"described {random.Next(3)}"),
        5 => new SetField(One<RecordField>(random), random.Next(40)),
        6 => new AddToField(One<RecordField>(random), random.Next(5)),
        7 => new MultiplyField(One<RecordField>(random), random.Next(3)),
        8 => new SetLink(One<RecordLink>(random), random.Next(4) == 0 ? null : Linked(random)),
        9 => new SetRecordFlag(One<RecordFlagKind>(random), random.Next(2) == 0),
        10 => new AddBipedSlot(30 + random.Next(8)),
        11 => new RemoveBipedSlot(30 + random.Next(8)),
        12 => new AddAttachParentSlot(Linked(random)),
        13 => new RemoveAttachParentSlot(Linked(random)),
        14 => new AddObjectModProperty(Property(random)),
        15 => new RemoveObjectModProperty(Property(random)),
        16 => new SwapObjectModPropertyForm(Linked(random), Linked(random)),
        17 => new DropObjectModProperties(random.Next(3) == 0 ? "Keywords" : null, Linked(random), random.Next(2) == 0),
        18 => new AddEntry(One<RecordList>(random), Linked(random), (short)random.Next(3)),
        19 => new RemoveEntry(One<RecordList>(random), Linked(random)),
        20 => new AddNamingRuleEntry(random.Next(2), $"name {random.Next(3)}", [Keyword(random)], random.Next(2)),
        21 => new AddEffect(Form(random), random.Next(9), random.Next(3), random.Next(3), random.Next(2) == 0),
        22 => new RemoveEffect(Form(random)),
        23 => new ClearEffects(),
        24 => new SetEffectValues(random.Next(3) == 0 ? null : Form(random), random.Next(2) == 0 ? null : random.Next(9), random.Next(3), null, random.Next(2) == 0 ? 2 : null),
        25 => new AddToEffectValues(Form(random), random.Next(3), random.Next(2), null),
        26 => new ReplaceLinks(Linked(random), Linked(random)),
        27 => new SetIngredient(Form(random), random.Next(4)),
        28 => new RemoveIngredient(Form(random)),
        29 => new AddCondition(Condition(random), random.Next(2) == 0),
        30 => new RemoveCondition(Condition(random)),
        31 => new AddToFormList(Form(random)),
        32 => new RemoveFromFormList(Form(random)),
        33 => new DistributeItem(Form(random), (short)random.Next(3), (short)random.Next(3), random.Next(2) == 0),
        34 => new RemoveItem(Form(random), First: random.Next(2) == 0),
        35 => new ClearItems(),
        36 => new FrameworkAction("Framework", "key", "value"),
        37 => new HasTrait("patcher:Trait"),
        38 => new NotTrait("patcher:Trait"),
        39 => new RenameObjectTemplates("From", "To"),
        // every other one a text, chosen without drawing so a seed's draws do not depend on it
        _ => _lastDraws++ % 2 == 0 ? new CarryField("Field")
            : new SetText((RecordText)(_lastDraws % Enum.GetValues<RecordText>().Length), $"text {_lastDraws % 3}", _lastDraws % 4 == 0 ? null : _lastDraws % 2),
    };

    private static T One<T>(Lcg random)
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        return values[random.Next(values.Length)];
    }
}
