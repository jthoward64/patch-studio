// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>Where things are in DynDOLOD's folder.</summary>
internal static class LodFolders
{
    public const string TexGenOutput = "TexGen_Output";

    public const string Output = "DynDOLOD_Output";

    /// <summary>What it writes of its messages, in its folder; it removes it when it starts.</summary>
    public const string Summary = "Summary";

    public const string SummaryIndex = "DynDOLOD_Index.html";

    public static string[] Outputs { get; } = [TexGenOutput, Output];

    /// <summary>What DynDOLOD keeps between runs.</summary>
    public static string Cache { get; } = Path.Combine(Settings(""), "Cache");

    public static string Settings(string folder) => Path.Combine(folder, "Edit Scripts", "DynDOLOD");

    /// <param name="folder">DynDOLOD's folder.</param>
    /// <param name="name"><c>TexGen</c>, or for DynDOLOD <c>Preset</c> when the user saved it and <c>Default</c> for what it starts with.</param>
    public static string Preset(string folder, string name) => Path.Combine(Settings(folder), "Presets", $"DynDOLOD_SSE_{name}.ini");

    /// <summary>Its longer log, which has the end also when the program is gone before the other one does.</summary>
    public static string DebugLog(string folder, string program) => Path.Combine(folder, "Logs", $"{program}_SSE_Debug_log.txt");

    public static string Log(string folder, string program) => Path.Combine(folder, "Logs", $"{program}_SSE_log.txt");
}
