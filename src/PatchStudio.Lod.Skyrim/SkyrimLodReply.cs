// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Serialization;

namespace PatchStudio.Lod.Skyrim;

/// <summary>What the helper tells of a run for Skyrim.</summary>
/// <param name="Problem">Why nothing was made; null when it was.</param>
/// <param name="NoGraphics">Whether that is for want of a graphics card to draw with.</param>
/// <param name="Built">How many worlds were not up to date.</param>
/// <param name="Unread">What was wrong with plugins, in lodlite's words.</param>
/// <param name="Undrawn">The trees that could not be drawn.</param>
/// <param name="Files">The files of the data folder it looked for, there or not, by path in it.</param>
/// <param name="Folders">The folders whose files it listed; empty for the data folder itself.</param>
internal sealed record SkyrimLodReply(
    string? Problem, bool NoGraphics, int Built, IReadOnlyList<string> Unread, IReadOnlyList<string> Undrawn, IReadOnlyList<string> Files, IReadOnlyList<string> Folders);

[JsonSerializable(typeof(SkyrimLodReply))]
internal sealed partial class SkyrimLodReplyJson : JsonSerializerContext;
