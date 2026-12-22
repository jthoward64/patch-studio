// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A line an actor speaks that no voice type has a sound file for, so the game plays it silent.</summary>
/// <param name="Response">The dialog responses record holding the line.</param>
/// <param name="Number">The line's number in its record.</param>
/// <param name="Plugin">The plugin whose folder under <c>Sound/Voice</c> the game looks in.</param>
/// <param name="FileName">The name the game looks for, without extension, the same in every voice type's folder.</param>
/// <param name="VoiceTypes">The editor IDs, which name their folders, of the voice types that can say it.</param>
/// <param name="OtherName">A file of the plugin's folder for the same record and number under another name, relative to the data folder; null when there is none.</param>
public sealed record UnvoicedLine(FormKey Response, int Number, ModKey Plugin, string FileName, IReadOnlyList<string> VoiceTypes, string? OtherName);

/// <summary>The spoken lines of the load order that lack a sound file.</summary>
/// <param name="Unvoiced">The lines no voice type has a file for, by plugin, record, then number.</param>
/// <param name="PartlyVoiced">How many lines of each plugin have a file for some voice types and none for others that can say them.</param>
/// <param name="WithoutLip">How many voice files of each plugin's lines have no lip data, so the speaker's mouth stays still; empty for a game whose lip data is not read.</param>
/// <param name="Lines">How many lines with words the game looks for a file of.</param>
/// <param name="Unsolved">The dialog responses records whose speakers could not be worked out, counted nowhere.</param>
/// <param name="UnreadablePlugins">Plugins left out of the reading, a lower plugin's version of their records counting instead.</param>
/// <param name="Looping">Actors and leveled lists that reach themselves through templates and entries, read without the link that closes the loop.</param>
public sealed record VoiceReading(
    IReadOnlyList<UnvoicedLine> Unvoiced, IReadOnlyDictionary<ModKey, int> PartlyVoiced, IReadOnlyDictionary<ModKey, int> WithoutLip, int Lines,
    IReadOnlyList<FormKey> Unsolved, IReadOnlyList<ModKey> UnreadablePlugins, IReadOnlyList<FormKey> Looping)
{
    /// <summary>The reading of a game whose voice lines are not read.</summary>
    public static VoiceReading None { get; } = new([], new Dictionary<ModKey, int>(), new Dictionary<ModKey, int>(), 0, [], [], []);
}
