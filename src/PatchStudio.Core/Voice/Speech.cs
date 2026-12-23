// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Voice;

/// <summary>What a condition asks of whoever speaks, as far as it tells who that can be.</summary>
internal enum SpokenTest
{
    Other,
    Id,
    VoiceType,
    Alias,
    Faction,
    Class,
    Race,
    Sex,
    Child,
    List,
}

/// <param name="Test">What is asked.</param>
/// <param name="Target">The record asked about; null for a test of none.</param>
/// <param name="Index">The alias for <see cref="SpokenTest.Alias"/>, 1 for female for <see cref="SpokenTest.Sex"/>.</param>
/// <param name="Or">Whether it is joined to the next condition by OR.</param>
/// <param name="Holds">Whether the comparison asks for the test to be true.</param>
internal sealed record SpokenCondition(SpokenTest Test, FormKey Target, int Index, bool Or, bool Holds);

/// <param name="Id">Its number in its quest.</param>
/// <param name="External">The alias of another quest it stands for.</param>
/// <param name="Voices">An actor, a faction, a voice type, or a list of voice types and actors, it also takes voices from.</param>
/// <param name="Forced">The reference it is always filled with.</param>
/// <param name="Created">The object it makes a reference to.</param>
/// <param name="Conditions">What whoever fills it must meet.</param>
/// <param name="Located">A reference of its location alias's own location, of its reference type.</param>
/// <param name="Unique">The unique actor it is filled with.</param>
/// <param name="Matched">Whether it is filled by a search at run time, which is not worked out.</param>
/// <param name="Voice">The voice type whoever fills it speaks with.</param>
internal sealed record SpokenAlias(
    int Id, (FormKey Quest, int Alias)? External, FormKey? Voices, FormKey? Forced, FormKey? Created, IReadOnlyList<SpokenCondition> Conditions,
    FormKey? Located, FormKey? Unique, bool Matched, FormKey? Voice);

/// <param name="Exported">False when its dialogue is kept out of voice export.</param>
/// <param name="Conditions">Its dialogue conditions.</param>
/// <param name="InScenes">Whether its dialogue conditions also hold for what its scenes have said.</param>
/// <param name="Aliases">Its reference aliases.</param>
internal sealed record SpokenQuest(bool Exported, IReadOnlyList<SpokenCondition> Conditions, bool InScenes, IReadOnlyList<SpokenAlias> Aliases);

/// <param name="Number">The response number.</param>
/// <param name="FileName">The sound file's name without extension, the same under every voice type.</param>
/// <param name="Text">Its words.</param>
internal sealed record SpokenLine(int Number, string FileName, string Text);

/// <summary>A dialog responses record as its winning plugin has it.</summary>
/// <param name="Key">The record.</param>
/// <param name="Topic">Its topic.</param>
/// <param name="Quest">Its topic's quest.</param>
/// <param name="SceneAlias">The alias a scene has say its topic.</param>
/// <param name="Shared">Whether it is shared for other records to use in place of their own lines.</param>
/// <param name="UsesShared">Whether it uses a shared record's lines in place of its own.</param>
/// <param name="Speaker">The one speaker it names.</param>
/// <param name="Conditions">Its conditions.</param>
/// <param name="Lines">Its lines with words and no sound of their own.</param>
internal sealed record SpokenResponses(
    FormKey Key, FormKey Topic, FormKey Quest, int? SceneAlias, bool Shared, bool UsesShared, FormKey? Speaker, IReadOnlyList<SpokenCondition> Conditions,
    IReadOnlyList<SpokenLine> Lines);

/// <param name="Key">The voice type.</param>
/// <param name="EditorId">Its editor ID, the name of its folder.</param>
/// <param name="DefaultIn">The plugins whose version of it allows default dialogue.</param>
/// <param name="Female">Whether it says it is a woman's.</param>
internal sealed record SpokenVoice(FormKey Key, string EditorId, IReadOnlyList<ModKey> DefaultIn, bool Female);

/// <summary>Who can speak in a load order and what there is to say, as one game's records give it.</summary>
internal sealed class Speech(IDisposable records) : IDisposable
{
    public required IReadOnlyList<SpokenVoice> Voices { get; init; }

    /// <summary>Actors, leveled lists and talking activators with the voice types each can have.</summary>
    public required IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> Speakers { get; init; }

    /// <summary>The actors the player can be, where the player speaks.</summary>
    public IReadOnlyList<FormKey> Players { get; init; } = [];

    /// <summary>The speakers a test of a target and index holds for.</summary>
    public required IReadOnlyDictionary<(SpokenTest Test, FormKey Target, int Index), IReadOnlyList<FormKey>> Groups { get; init; }

    /// <summary>A form list's items; null for a record that is no form list.</summary>
    public required Func<FormKey, IReadOnlyList<FormKey>?> List { get; init; }

    public required Func<FormKey, SpokenQuest?> Quest { get; init; }

    /// <summary>The records using each shared record's lines.</summary>
    public required IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> SharedUsers { get; init; }

    public required Func<FormKey, SpokenResponses?> Find { get; init; }

    public required IEnumerable<SpokenResponses> Responses { get; init; }

    /// <summary>Actors and leveled lists that reach themselves through templates and entries, read without the link that closes the loop.</summary>
    public required IReadOnlyList<FormKey> Looping { get; init; }

    public void Dispose() => records.Dispose();
}
