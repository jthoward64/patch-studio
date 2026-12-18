// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Tests.Views;

internal sealed class FakeProblems(params string[] problems) : IProblemList
{
    public IReadOnlyList<string> Problems { get; } = problems;
}
