// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PatchStudio.Synthesis.Settings;

/// <summary>A patcher's settings as a tree to edit and the JSON it writes.</summary>
public static class SettingsTree
{
    // other scripts stay readable in the JSON view
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <param name="type">What the settings take.</param>
    /// <param name="json">The settings, as <see cref="ISettingsReader.Write"/> gives them.</param>
    public static SettingNode Read(SettingType type, string json) => SettingNode.Of(new SettingMember("", "", null, null, type, null), JsonNode.Parse(json));

    public static string Write(SettingNode settings) => settings.Write()?.ToJsonString(Indented) ?? "null";
}
