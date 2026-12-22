// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Health;
using Shouldly;

namespace PatchStudio.Tests.Health;

public sealed class ProblemKindTextTests
{
    [Fact]
    public void EveryReasonAFrameworksLinesGoUnreadOrALayersSourcesStillApplyHasANameOfItsOwn()
    {
        string?[] names =
        [
            .. Enum.GetValues<UnreadKind>().Select(k => ProblemKindText.Of(ProjectProblems.Of(new FrameworkLinesUnread("SPID", k, [], []), null).Finding.Code)),
            .. Enum.GetValues<SupersededReason>().Select(r => ProblemKindText.Of($"{nameof(LayerSupersedes)}.{r}")),
        ];

        names.ShouldAllBe(n => !string.IsNullOrEmpty(n));
        names.ShouldBeUnique();
        ProblemKindText.Of("Unheard").ShouldBeNull();
    }
}
