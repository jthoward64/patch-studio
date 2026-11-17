// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>Decides which fields an inspector view shows.</summary>
public interface IFieldFilter
{
    bool Matches(InspectedField field);
}
