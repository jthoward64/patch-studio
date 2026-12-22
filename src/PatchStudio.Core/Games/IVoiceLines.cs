// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Voice;

namespace PatchStudio.Core.Games;

/// <summary>Reads who can speak and what there is to say from one game's records: the only place finding unvoiced lines differs between games.</summary>
internal interface IVoiceLines
{
    /// <summary>Whether the game's lip data is of the form <see cref="LipFile"/> reads.</summary>
    bool HasLipFormat { get; }

    /// <param name="loadOrder">The plugins, the lowest first.</param>
    Speech Read(IReadOnlyList<IModGetter> loadOrder);
}
