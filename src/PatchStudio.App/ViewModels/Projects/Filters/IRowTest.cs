// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Picks the rows with one value of a filter, such as the armors for one race.</summary>
internal interface IRowTest
{
    /// <summary>Whether it is asked last, handed only the rows every other chip passes; a row it was not handed passes.</summary>
    bool OfTheRest => false;

    /// <summary>Whether <see cref="Prepare"/> answers at once for the scope.</summary>
    bool Ready(FilterScope scope);

    /// <returns>Whether a row has the value, as the scope leaves the records; null when a roll the game makes decides it.</returns>
    Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel);
}
