// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Edits as project file elements; forms are written in <c>FormKey</c> form (<c>000801:Plugin.esp</c>).</summary>
internal static class EditXml
{
    public static XElement ToXml(Edit edit) => edit.Change switch
    {
        AddKeyword c => Keyword("addKeyword", edit.Target, c.Keyword),
        RemoveKeyword c => Keyword("removeKeyword", edit.Target, c.Keyword),
        SetName c => Element("setName", edit.Target, ("name", c.Name)),
        AddNameTag c => Element("addNameTag", edit.Target, ("position", c.Position.ToString()), ("text", c.Text)),
        SetField c => Element("setField", edit.Target, ("field", c.Field.ToString()), ("value", c.Value.ToString("R", CultureInfo.InvariantCulture))),
        DistributeItem c => Element(
            "distributeItem", edit.Target, ("item", c.Item.ToString()), ("level", Number(c.Level)), ("count", Number(c.Count))),
        AddToFormList c => Element("addToFormList", edit.Target, ("item", c.Item.ToString())),
        AddBipedSlot c => Element("addBipedSlot", edit.Target, ("slot", c.Slot.ToString(CultureInfo.InvariantCulture))),
        RemoveBipedSlot c => Element("removeBipedSlot", edit.Target, ("slot", c.Slot.ToString(CultureInfo.InvariantCulture))),
        AddToField c => Element("addToField", edit.Target, ("field", c.Field.ToString()), ("amount", c.Amount.ToString("R", CultureInfo.InvariantCulture))),
        MultiplyField c => Element("multiplyField", edit.Target, ("field", c.Field.ToString()), ("factor", c.Factor.ToString("R", CultureInfo.InvariantCulture))),
        FrameworkAction c => Element("frameworkAction", edit.Target, ("framework", c.Framework), ("key", c.Key), ("value", c.Value)),
    };

    /// <returns>Null when the element is no Edit this version knows, or is incomplete.</returns>
    public static Edit? FromXml(XElement e) => Form(e, "target") is { } target && ChangeOf(e) is { } change ? new Edit(target, change) : null;

    private static Change? ChangeOf(XElement e) => e.Name.LocalName switch
    {
        "addKeyword" when KeywordOf(e) is { } keyword => new AddKeyword(keyword),
        "removeKeyword" when KeywordOf(e) is { } keyword => new RemoveKeyword(keyword),
        "setName" when Text(e, "name") is { } name => new SetName(name),
        "addNameTag" when Enum.TryParse<NameTagPosition>(Text(e, "position"), out var position) && Text(e, "text") is { } text =>
            new AddNameTag(position, text),
        "setField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field)
            && double.TryParse(Text(e, "value"), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) =>
            new SetField(field, value),
        "distributeItem" when Form(e, "item") is { } item
            && short.TryParse(Text(e, "level"), CultureInfo.InvariantCulture, out var level)
            && short.TryParse(Text(e, "count"), CultureInfo.InvariantCulture, out var count) =>
            new DistributeItem(item, level, count),
        "addToFormList" when Form(e, "item") is { } item => new AddToFormList(item),
        "addBipedSlot" when Slot(e) is { } slot => new AddBipedSlot(slot),
        "removeBipedSlot" when Slot(e) is { } slot => new RemoveBipedSlot(slot),
        "addToField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field)
            && double.TryParse(Text(e, "amount"), NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) =>
            new AddToField(field, amount),
        "multiplyField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field)
            && double.TryParse(Text(e, "factor"), NumberStyles.Float, CultureInfo.InvariantCulture, out var factor) =>
            new MultiplyField(field, factor),
        "frameworkAction" when Text(e, "framework") is { } framework && Text(e, "key") is { } key && Text(e, "value") is { } value =>
            new FrameworkAction(framework, key, value),
        _ => null,
    };

    private static XElement Keyword(string name, FormKey target, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => Element(name, target, ("keyword", form.FormKey.ToString())),
        RuntimeKeyword runtime => Element(name, target, ("runtimeKeyword", runtime.EditorId)),
    };

    private static KeywordRef? KeywordOf(XElement e) =>
        Form(e, "keyword") is { } form ? new KeywordForm(form)
        : Text(e, "runtimeKeyword") is { Length: > 0 } editorId ? new RuntimeKeyword(editorId)
        : null;

    private static XElement Element(string name, FormKey target, params (string Name, string Value)[] attributes) =>
        new(Name(name), new XAttribute("target", target.ToString()), attributes.Select(a => new XAttribute(a.Name, a.Value)));

    private static int? Slot(XElement e) =>
        int.TryParse(Text(e, "slot"), CultureInfo.InvariantCulture, out var slot) && slot is >= BipedSlotFlags.First and <= BipedSlotFlags.Last ? slot : null;

    private static string Number(short value) => value.ToString(CultureInfo.InvariantCulture);

    private static string? Text(XElement e, string attribute) => (string?)e.Attribute(attribute);

    private static FormKey? Form(XElement e, string attribute) => FormKey.TryFactory(Text(e, attribute), out var key) ? key : null;
}
