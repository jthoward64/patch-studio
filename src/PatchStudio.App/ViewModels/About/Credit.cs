// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.About;

/// <summary>A third-party component shipped with the app.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Licence">The licence it ships under.</param>
/// <param name="Packages">The NuGet packages it comes in.</param>
internal sealed record Credit(string Name, string Licence, IReadOnlyList<string> Packages);
