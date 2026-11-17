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
    public static XElement ToXml(Edit edit) => edit switch
    {
        AddKeyword e => Keyword("addKeyword", e.Target, e.Keyword),
        RemoveKeyword e => Keyword("removeKeyword", e.Target, e.Keyword),
        SetName e => Element("setName", e.Target, ("name", e.Name)),
        AddNameTag e => Element("addNameTag", e.Target, ("position", e.Position.ToString()), ("text", e.Text)),
        SetField e => Element("setField", e.Target, ("field", e.Field.ToString()), ("value", e.Value.ToString("R", CultureInfo.InvariantCulture))),
        DistributeItem e => Element(
            "distributeItem", e.Target, ("item", e.Item.ToString()), ("level", Number(e.Level)), ("count", Number(e.Count))),
        AddToFormList e => Element("addToFormList", e.Target, ("item", e.Item.ToString())),
        AddBipedSlot e => Element("addBipedSlot", e.Target, ("slot", e.Slot.ToString(CultureInfo.InvariantCulture))),
        RemoveBipedSlot e => Element("removeBipedSlot", e.Target, ("slot", e.Slot.ToString(CultureInfo.InvariantCulture))),
    };

    /// <returns>Null when the element is no Edit this version knows, or is incomplete.</returns>
    public static Edit? FromXml(XElement e) => Form(e, "target") is not { } target ? null : e.Name.LocalName switch
    {
        "addKeyword" when KeywordOf(e) is { } keyword => new AddKeyword(target, keyword),
        "removeKeyword" when KeywordOf(e) is { } keyword => new RemoveKeyword(target, keyword),
        "setName" when Text(e, "name") is { } name => new SetName(target, name),
        "addNameTag" when Enum.TryParse<NameTagPosition>(Text(e, "position"), out var position) && Text(e, "text") is { } text =>
            new AddNameTag(target, position, text),
        "setField" when Enum.TryParse<RecordField>(Text(e, "field"), out var field)
            && double.TryParse(Text(e, "value"), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) =>
            new SetField(target, field, value),
        "distributeItem" when Form(e, "item") is { } item
            && short.TryParse(Text(e, "level"), CultureInfo.InvariantCulture, out var level)
            && short.TryParse(Text(e, "count"), CultureInfo.InvariantCulture, out var count) =>
            new DistributeItem(target, item, level, count),
        "addToFormList" when Form(e, "item") is { } item => new AddToFormList(target, item),
        "addBipedSlot" when Slot(e) is { } slot => new AddBipedSlot(target, slot),
        "removeBipedSlot" when Slot(e) is { } slot => new RemoveBipedSlot(target, slot),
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
