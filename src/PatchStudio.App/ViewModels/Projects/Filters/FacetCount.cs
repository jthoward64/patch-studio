// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>How many rows have a value.</summary>
/// <param name="Held">Of those every other kind's chips pass, so choosing among its own kind's values never changes it.</param>
/// <param name="Left">Of those, the ones its own kind's chips needing all their values pass too.</param>
internal readonly record struct FacetCount(int Held, int Left)
{
    /// <returns>With as many more rows, passed by its own kind's chips needing all their values or not.</returns>
    public FacetCount Plus(int rows, bool left) => new(Held + rows, left ? Left + rows : Left);
}
