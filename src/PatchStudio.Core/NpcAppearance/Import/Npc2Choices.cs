// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists.ModManagers;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>NPC Plugin Chooser 2's choices: its settings with the appearance mods they name, an Export Choices file, or the token its patcher writes.</summary>
internal static class Npc2Choices
{
    public static IReadOnlyList<ImportedFace> Of(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return [];
        }
        if (root.Object("SelectedAppearanceMods") is { } selected)
        {
            var mods = root.TryGetProperty("ModSettings", out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray().Where(m => m.ValueKind == JsonValueKind.Object && m.Text("DisplayName") is not null)
                    .GroupBy(m => m.Text("DisplayName")!, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase)
                : [];
            return [.. selected.EnumerateObject().Select(s => Selected(s.Name, s.Value, mods)).OfType<ImportedFace>()];
        }
        if (root.Object("ProcessedNpcs") is { } processed)
        {
            return
            [
                .. processed.EnumerateObject().Select(p => p.Value.ValueKind == JsonValueKind.Object && Form(p.Name) is { } npc && Plugin(p.Value.Text("AppearancePlugin")) is { } plugin
                    ? new ImportedFace(npc, Donor(npc, p.Value.Text("SourceNpcFormKey")), [plugin], [])
                    : null).OfType<ImportedFace>(),
            ];
        }
        return
        [
            .. root.EnumerateObject().Select(p => p.Value.ValueKind == JsonValueKind.Object && Form(p.Name) is { } npc && p.Value.Text("ModName") is { } mod
                ? new ImportedFace(npc, Donor(npc, p.Value.Text("SourceNpcFormKey")), [], [mod])
                : null).OfType<ImportedFace>(),
        ];
    }

    // the plugin and folders NPC2 takes a face from, as its validator does
    private static ImportedFace? Selected(string key, JsonElement value, Dictionary<string, JsonElement> mods)
    {
        if (value.ValueKind != JsonValueKind.Object || Form(key) is not { } npc || value.Text("Item1") is not { } name)
        {
            return null;
        }
        var donor = Donor(npc, value.Text("Item2"));
        var source = donor ?? npc;
        if (!mods.TryGetValue(name, out var mod))
        {
            return new ImportedFace(npc, donor, [], [name]);
        }
        var folders = Strings(mod, "CorrespondingFolderPaths").Select(p => p.TrimEnd('\\', '/')).Select(p => p[(p.LastIndexOfAny(['\\', '/']) + 1)..]).Reverse().ToList();
        var faceGenOnly = mod.Flag("IsFaceGenOnlyEntry") == true || Strings(mod, "FaceGenOnlyNpcFormKeys").Select(Form).Contains(source);
        var resourceOnly = Strings(mod, "ResourceOnlyModKeys").Select(Plugin).ToHashSet();
        IReadOnlyList<ModKey> plugins = faceGenOnly ? [source.ModKey]
            : mod.Entries("NpcPluginDisambiguation").FirstOrDefault(d => Form(d.Name) == source) is { Value.ValueKind: JsonValueKind.String } chosen && Plugin(chosen.Value.GetString()) is { } picked ? [picked]
            : [.. Strings(mod, "CorrespondingModKeys").Select(Plugin).OfType<ModKey>().Where(p => !resourceOnly.Contains(p)).Reverse()];
        return new ImportedFace(npc, donor, plugins, folders);
    }

    private static IEnumerable<string> Strings(JsonElement element, string name) => element.TryGetProperty(name, out var value) ? value.Strings() : [];

    private static FormKey? Donor(FormKey npc, string? source) => Form(source) is { } donor && donor != npc ? donor : null;

    private static FormKey? Form(string? text) => text is not null && FormKey.TryFactory(text, out var key) ? key : null;

    private static ModKey? Plugin(string? name) => !string.IsNullOrWhiteSpace(name) && ModKey.TryFromFileName(name, out var key) ? (ModKey?)key : null;
}
