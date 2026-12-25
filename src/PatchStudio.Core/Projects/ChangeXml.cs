// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Changes as project file elements; forms are written in <c>FormKey</c> form (<c>000801:Plugin.esp</c>).</summary>
internal static class ChangeXml
{
    public static XElement ToXml(Change change) => change switch
    {
        AddKeyword c => Keyword("addKeyword", c.Keyword),
        RemoveKeyword c => Keyword("removeKeyword", c.Keyword),
        AddNamingRuleEntry c => NamingRuleEntry(c),
        RenameObjectTemplates c => Element("renameObjectTemplates", ("from", c.From), ("to", c.To)),
        SetName c => Element("setName", ("name", c.Name)),
        SetDescription c => Element("setDescription", ("text", c.Text)),
        SetText c => Element(
            "setText", [("text", c.Text.ToString()), ("value", c.Value), .. c.Index is { } index ? [("index", index.ToString(CultureInfo.InvariantCulture))] : Array.Empty<(string, string)>()]),
        AddNameTag c => Element("addNameTag", ("position", c.Position.ToString()), ("text", c.Text)),
        SetField c => Element("setField", ("field", c.Field.ToString()), ("value", c.Value.ToString("R", CultureInfo.InvariantCulture))),
        DistributeItem c => Element(
            "distributeItem",
            [
                ("item", c.Item.ToString()), ("level", Number(c.Level)), ("count", Number(c.Count)),
                .. c.Once ? [("once", "true")] : Array.Empty<(string, string)>(),
                .. c.ChanceNone != 0 ? [("chanceNone", c.ChanceNone.ToString(CultureInfo.InvariantCulture))] : Array.Empty<(string, string)>(),
            ]),
        RemoveItem c => Element(
            "removeItem",
            [
                ("item", c.Item.ToString()),
                .. Bound("minLevel", c.MinLevel), .. Bound("maxLevel", c.MaxLevel), .. Bound("minCount", c.MinCount), .. Bound("maxCount", c.MaxCount),
                .. c.First ? [("first", "true")] : Array.Empty<(string, string)>(),
            ]),
        ClearItems => Element("clearItems"),
        AddToFormList c => Element(
            "addToFormList",
            [("item", c.Item.ToString()), .. c.Pair is { } pair ? [("pairList", pair.List.ToString()), ("pairItem", pair.Item.ToString())] : Array.Empty<(string, string)>()]),
        RemoveFromFormList c => Element("removeFromFormList", ("item", c.Item.ToString())),
        AddBipedSlot c => Element("addBipedSlot", ("slot", c.Slot.ToString(CultureInfo.InvariantCulture))),
        RemoveBipedSlot c => Element("removeBipedSlot", ("slot", c.Slot.ToString(CultureInfo.InvariantCulture))),
        AddToField c => Element("addToField", [("field", c.Field.ToString()), ("amount", Exact(c.Amount)), .. Kept(c.Whole)]),
        MultiplyField c => Element("multiplyField", [("field", c.Field.ToString()), ("factor", Exact(c.Factor)), .. Kept(c.Whole)]),
        SetLink c => Element("setLink", [("link", c.Link.ToString()), .. c.Value is { } form ? [("form", form.ToString())] : Array.Empty<(string, string)>()]),
        AddAttachParentSlot c => Element("addAttachParentSlot", ("slot", c.Slot.ToString())),
        RemoveAttachParentSlot c => Element("removeAttachParentSlot", ("slot", c.Slot.ToString())),
        SetRecordFlag c => Element("setFlag", ("flag", c.Flag.ToString()), ("on", c.On ? "true" : "false")),
        AddObjectModProperty c => Property("addObjectModProperty", c.Property),
        RemoveObjectModProperty c => Property("removeObjectModProperty", c.Property),
        SwapObjectModPropertyForm c => Element("swapObjectModPropertyForm", ("from", c.From.ToString()), ("to", c.To.ToString())),
        DropObjectModProperties c => Element("dropObjectModProperties", [
            .. c.Name is { } name ? [("name", name)] : Array.Empty<(string, string)>(),
            .. c.Form is { } form ? [("form", form.ToString())] : Array.Empty<(string, string)>(),
            .. c.Pair ? [("pair", "true")] : Array.Empty<(string, string)>()]),
        AddEntry c => Element("addEntry", ("list", c.List.ToString()), ("form", c.Form.ToString()), ("rank", c.Rank.ToString(CultureInfo.InvariantCulture))),
        RemoveEntry c => Element("removeEntry", ("list", c.List.ToString()), ("form", c.Form.ToString())),
        ReplaceLinks c => Element("replaceLinks", ("from", c.From.ToString()), ("to", c.To.ToString())),
        AddEffect c => Element("addEffect", [("effect", c.Effect.ToString()), ("magnitude", Real(c.Magnitude)), ("area", Whole(c.Area)), ("duration", Whole(c.Duration)), .. c.First ? [("first", "true")] : Array.Empty<(string, string)>()]),
        RemoveEffect c => Element("removeEffect", ("effect", c.Effect.ToString())),
        ClearEffects => Element("clearEffects"),
        SetIngredient c => Element("setIngredient", ("item", c.Item.ToString()), ("count", Whole(c.Count))),
        RemoveIngredient c => Element("removeIngredient", ("item", c.Item.ToString())),
        AddCondition c => Element("addCondition", [.. Condition(c.Condition), .. c.First ? [("first", "true")] : Array.Empty<(string, string)>()]),
        RemoveCondition c => Element("removeCondition", [.. Condition(c.Condition)]),
        SetEffectValues c => Element("setEffectValues", [.. Optional(("effect", c.Effect?.ToString())), .. EffectValues(c.Magnitude, c.Area, c.Duration), .. Optional(("magnitudeFactor", c.MagnitudeFactor is { } f ? Real(f) : null))]),
        AddToEffectValues c => Element("addToEffectValues", [("effect", c.Effect.ToString()), .. EffectValues(c.Magnitude, c.Area, c.Duration)]),
        FrameworkAction c => Element("frameworkAction", ("framework", c.Framework), ("key", c.Key), ("value", c.Value)),
        SetStatRange c => Element(
            "setStatRange",
            [
            ("stat", c.Stat.ToString()), ("min", Exact(c.Range.Min)), ("max", Exact(c.Range.Max)), ("bias", Exact(c.Range.Bias)), ("mult", Exact(c.Range.Mult)),
            .. c.Range.Enabled ? Array.Empty<(string, string)>() : [("enabled", "false")]]),
        HasTrait c => Element(
            "hasTrait",
            [
                ("trait", c.Trait), .. Optional(("recipe", c.Recipe)), .. Optional(("source", c.Because?.Rule.Path)), .. Optional(("line", c.Because is { } b ? Whole(b.Rule.Line) : null)),
                .. Optional(("reason", c.Because?.Reason)),
                .. Optional(("number", c.Value is NumberValue number ? number.Value.ToString("R", CultureInfo.InvariantCulture) : null)), .. Optional(("text", c.Value is TextValue text ? text.Value : null)),
            ]),
        NotTrait c => Element("notTrait", ("trait", c.Trait)),
        CarryField c => Element("carryField", [("field", c.Field), .. Optional(("value", c.Value))]),
    };

    /// <returns>Null when the element is no change this version knows, or is incomplete.</returns>
    public static Change? FromXml(XElement e) => e.Name.LocalName switch
    {
        "addKeyword" when KeywordOf(e) is { } keyword => new AddKeyword(keyword),
        "removeKeyword" when KeywordOf(e) is { } keyword => new RemoveKeyword(keyword),
        "renameObjectTemplates" when Text(e, "from") is { } from && Text(e, "to") is { } to => new RenameObjectTemplates(from, to),
        "addNamingRuleEntry" => NamingRuleEntryOf(e),
        "setName" when Text(e, "name") is { } name => new SetName(name),
        "setDescription" when Text(e, "text") is { } description => new SetDescription(description),
        "setText" when Enum.TryParse<RecordText>(Text(e, "text"), out var text) && Text(e, "value") is { } value => TextOf(e, text, value),
        "addNameTag" when Enum.TryParse<NameTagPosition>(Text(e, "position"), out var position) && Text(e, "text") is { } text =>
            new AddNameTag(position, text),
        "setField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field)
            && double.TryParse(Text(e, "value"), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) =>
            new SetField(field, value),
        "distributeItem" when Form(e, "item") is { } item
            && short.TryParse(Text(e, "level"), CultureInfo.InvariantCulture, out var level)
            && int.TryParse(Text(e, "count"), CultureInfo.InvariantCulture, out var count) =>
            new DistributeItem(
                item, level, count, Text(e, "once") == "true",
                byte.TryParse(Text(e, "chanceNone"), CultureInfo.InvariantCulture, out var chanceNone) ? chanceNone : (byte)0),
        "removeItem" when Form(e, "item") is { } item =>
            new RemoveItem(item, WholeOf(e, "minLevel"), WholeOf(e, "maxLevel"), WholeOf(e, "minCount"), WholeOf(e, "maxCount"), Text(e, "first") == "true"),
        "clearItems" => new ClearItems(),
        "addToFormList" when Form(e, "item") is { } item =>
            new AddToFormList(item, Form(e, "pairList") is { } list && Form(e, "pairItem") is { } paired ? new FormListEntry(list, paired) : null),
        "removeFromFormList" when Form(e, "item") is { } item => new RemoveFromFormList(item),
        "addBipedSlot" when Slot(e) is { } slot => new AddBipedSlot(slot),
        "removeBipedSlot" when Slot(e) is { } slot => new RemoveBipedSlot(slot),
        "addToField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field) && ExactOf(e, "amount") is { } amount && KeptOf(e, out var whole) =>
            new AddToField(field, amount, whole),
        "multiplyField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field) && ExactOf(e, "factor") is { } factor && KeptOf(e, out var whole) =>
            new MultiplyField(field, factor, whole),
        "setLink" when Enum.TryParse<RecordLink>(Text(e, "link"), out var link) => new SetLink(link, Form(e, "form")),
        "addAttachParentSlot" when Form(e, "slot") is { } slot => new AddAttachParentSlot(slot),
        "removeAttachParentSlot" when Form(e, "slot") is { } slot => new RemoveAttachParentSlot(slot),
        "setFlag" when Enum.TryParse<RecordFlagKind>(Text(e, "flag"), out var flag) && bool.TryParse(Text(e, "on"), out var on) => new SetRecordFlag(flag, on),
        "addObjectModProperty" when PropertyOf(e) is { } property => new AddObjectModProperty(property),
        "removeObjectModProperty" when PropertyOf(e) is { } property => new RemoveObjectModProperty(property),
        "replaceLinks" when Form(e, "from") is { } from && Form(e, "to") is { } to => new ReplaceLinks(from, to),
        "swapObjectModPropertyForm" when Form(e, "from") is { } from && Form(e, "to") is { } to => new SwapObjectModPropertyForm(from, to),
        "dropObjectModProperties" when Text(e, "name") is { } name => new DropObjectModProperties(name),
        "dropObjectModProperties" when Form(e, "form") is { } form => new DropObjectModProperties(null, form, Text(e, "pair") == "true"),
        "addEntry" when Enum.TryParse<RecordList>(Text(e, "list"), out var list) && Form(e, "form") is { } form
            && short.TryParse(Text(e, "rank"), CultureInfo.InvariantCulture, out var rank) => new AddEntry(list, form, rank),
        "removeEntry" when Enum.TryParse<RecordList>(Text(e, "list"), out var list) && Form(e, "form") is { } form => new RemoveEntry(list, form),
        "addEffect" when Form(e, "effect") is { } effect && RealOf(e, "magnitude") is { } magnitude && WholeOf(e, "area") is { } area && WholeOf(e, "duration") is { } duration =>
            new AddEffect(effect, magnitude, area, duration, Text(e, "first") == "true"),
        "removeEffect" when Form(e, "effect") is { } effect => new RemoveEffect(effect),
        "clearEffects" => new ClearEffects(),
        "setIngredient" when Form(e, "item") is { } item && WholeOf(e, "count") is { } count => new SetIngredient(item, count),
        "removeIngredient" when Form(e, "item") is { } item => new RemoveIngredient(item),
        "addCondition" when ConditionOf(e) is { } condition => new AddCondition(condition, Text(e, "first") == "true"),
        "removeCondition" when ConditionOf(e) is { } condition => new RemoveCondition(condition),
        "setEffectValues" => new SetEffectValues(Form(e, "effect"), RealOf(e, "magnitude"), WholeOf(e, "area"), WholeOf(e, "duration"), RealOf(e, "magnitudeFactor")),
        "addToEffectValues" when Form(e, "effect") is { } effect => new AddToEffectValues(effect, RealOf(e, "magnitude"), WholeOf(e, "area"), WholeOf(e, "duration")),
        "frameworkAction" when Text(e, "framework") is { } framework && Text(e, "key") is { } key && Text(e, "value") is { } value =>
            new FrameworkAction(framework, key, value),
        "setStatRange" when Enum.TryParse<NpcStat>(Text(e, "stat"), out var stat) && ExactOf(e, "min") is { } min && ExactOf(e, "max") is { } max
            && ExactOf(e, "bias") is { } bias && ExactOf(e, "mult") is { } mult =>
            new SetStatRange(stat, new StatRange(min, max, bias, mult, Text(e, "enabled") != "false")),
        "hasTrait" when Text(e, "trait") is { } trait => new HasTrait(
            trait, Text(e, "recipe"), Because(e), ValueOf(e)),
        "notTrait" when Text(e, "trait") is { } trait => new NotTrait(trait),
        "carryField" when Text(e, "field") is { } field => new CarryField(field, Text(e, "value")),
        _ => null,
    };

    internal static XElement Keyword(string name, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => Element(name, ("keyword", form.FormKey.ToString())),
        RuntimeKeyword runtime => Element(name, ("runtimeKeyword", runtime.EditorId)),
    };

    private static XElement NamingRuleEntry(AddNamingRuleEntry entry)
    {
        var element = Element(
            "addNamingRuleEntry",
            ("set", entry.Set.ToString(CultureInfo.InvariantCulture)),
            ("text", entry.Text),
            ("order", entry.Order.ToString(CultureInfo.InvariantCulture)));
        element.Add(entry.Keywords.Select(k => Keyword("keyword", k)));
        return element;
    }

    private static AddNamingRuleEntry? NamingRuleEntryOf(XElement e)
    {
        var keywords = e.Elements(Name("keyword")).Select(KeywordOf).ToList();
        return int.TryParse(Text(e, "set"), NumberStyles.None, CultureInfo.InvariantCulture, out var set)
            && int.TryParse(Text(e, "order"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var order)
            && Text(e, "text") is { } text && !keywords.Contains(null)
            ? new AddNamingRuleEntry(set, text, [.. keywords.OfType<KeywordRef>()], order)
            : null;
    }

    internal static KeywordRef? KeywordOf(XElement e) =>
        Form(e, "keyword") is { } form ? new KeywordForm(form)
        : Text(e, "runtimeKeyword") is { Length: > 0 } editorId ? new RuntimeKeyword(editorId)
        : null;

    internal static XElement Element(string name, params (string Name, string Value)[] attributes) =>
        new(Name(name), attributes.Select(a => new XAttribute(a.Name, a.Value)));

    private static int? Slot(XElement e) =>
        int.TryParse(Text(e, "slot"), CultureInfo.InvariantCulture, out var slot) && slot is >= BipedSlotFlags.First and <= BipedSlotFlags.Last ? slot : null;

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Exact(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static double? ExactOf(XElement e, string attribute) => double.TryParse(Text(e, attribute), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static IEnumerable<(string Name, string Value)> Kept(WholeResult? whole) => whole is null
        ? []
        :
        [
            ("rounding", whole.Rounding.ToString()), ("min", Exact(whole.Min)), ("max", Exact(whole.Max)),
            .. whole.Rejects ? [("rejects", "true")] : Array.Empty<(string, string)>(),
            .. whole.Snaps ? [("snaps", "true")] : Array.Empty<(string, string)>(),
            .. whole.PerOne != 1 ? [("perOne", Exact(whole.PerOne))] : Array.Empty<(string, string)>(),
        ];

    // false when it is there but incomplete
    private static bool KeptOf(XElement e, out WholeResult? whole)
    {
        whole = null;
        if (Text(e, "rounding") is not { } name)
        {
            return true;
        }
        if (Enum.TryParse<MidpointRounding>(name, out var rounding) && ExactOf(e, "min") is { } min && ExactOf(e, "max") is { } max && min <= max)
        {
            whole = new WholeResult(rounding, min, max, Text(e, "rejects") == "true", Text(e, "snaps") == "true", ExactOf(e, "perOne") ?? 1);
        }
        return whole is not null;
    }

    private static SetText? TextOf(XElement e, RecordText text, string value) => Text(e, "index") switch
    {
        null => new SetText(text, value),
        var index when int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out var at) => new SetText(text, value, at),
        _ => null,
    };

    private static string Real(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static IEnumerable<(string Name, string Value)> Condition(RecordCondition condition) =>
    [
        ("function", condition.Function),
        .. Optional(("parameter", condition.Parameter?.ToString())),
        ("operator", condition.Operator),
        .. Optional(("value", condition.Value?.ToString("R", CultureInfo.InvariantCulture))),
        .. Optional(("global", condition.Global?.ToString())),
        .. condition.Or ? [("or", "true")] : Array.Empty<(string, string)>(),
        .. Optional(("runOn", condition.RunOn)),
        .. Optional(("reference", condition.Reference?.ToString())),
    ];

    private static RecordCondition? ConditionOf(XElement e) => Text(e, "function") is { } function && Text(e, "operator") is { } comparison
        ? new RecordCondition(
            function, Form(e, "parameter"), comparison,
            double.TryParse(Text(e, "value"), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null,
            Form(e, "global"), Text(e, "or") == "true", RunOn: Text(e, "runOn"), Reference: Form(e, "reference"))
        : null;

    private static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static RuleReason? Because(XElement e) =>
        Text(e, "source") is { } source && WholeOf(e, "line") is { } line && Text(e, "reason") is { } reason ? new RuleReason(new RuleSource(source, line), reason) : null;

    private static TraitValue? ValueOf(XElement e) =>
        double.TryParse(Text(e, "number"), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? TraitValue.Of(number)
        : Text(e, "text") is { } text ? TraitValue.Of(text)
        : null;

    private static float? RealOf(XElement e, string attribute) => float.TryParse(Text(e, attribute), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static int? WholeOf(XElement e, string attribute) => int.TryParse(Text(e, attribute), CultureInfo.InvariantCulture, out var value) ? value : null;

    private static IEnumerable<(string Name, string Value)> Optional((string Name, string? Value) attribute) => attribute.Value is { } value ? [(attribute.Name, value)] : [];

    private static IEnumerable<(string Name, string Value)> EffectValues(float? magnitude, int? area, int? duration) =>
        [.. Optional(("magnitude", magnitude is { } m ? Real(m) : null)), .. Optional(("area", area is { } a ? Whole(a) : null)), .. Optional(("duration", duration is { } d ? Whole(d) : null))];

    private static IEnumerable<(string Name, string Value)> Bound(string name, int? value) => Optional((name, value is { } bound ? Whole(bound) : null));

    private static XElement Property(string name, ObjectModProperty property) => Element(
        name,
        [
            ("name", property.Name), ("type", property.Type.ToString()), ("function", property.Function.ToString()),
            ("value", property.Value.ToString("R", CultureInfo.InvariantCulture)), ("value2", property.Value2.ToString("R", CultureInfo.InvariantCulture)),
            .. property.Form is { } form ? [("form", form.ToString())] : Array.Empty<(string, string)>(),
        ]);

    private static ObjectModProperty? PropertyOf(XElement e) =>
        Text(e, "name") is { } name
        && Enum.TryParse<ObjectModValueType>(Text(e, "type"), out var type)
        && Enum.TryParse<ObjectModFunction>(Text(e, "function"), out var function)
        && double.TryParse(Text(e, "value"), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && double.TryParse(Text(e, "value2"), NumberStyles.Float, CultureInfo.InvariantCulture, out var value2)
            ? new ObjectModProperty(name, type, function, value, value2, Form(e, "form"))
            : null;

    internal static string? Text(XElement e, string attribute) => (string?)e.Attribute(attribute);

    internal static FormKey? Form(XElement e, string attribute) => FormKey.TryFactory(Text(e, attribute), out var key) ? key : null;
}
