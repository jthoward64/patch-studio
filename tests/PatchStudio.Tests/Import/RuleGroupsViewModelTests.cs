// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Import;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Import;
using Shouldly;

namespace PatchStudio.Tests.Import;

public sealed class RuleGroupsViewModelTests
{
    [Fact]
    public void EveryGroupStartsTickedAndImportGivesTheTickedOnesUntilNoneAre()
    {
        var sla = new ImportGroup(ImportGroupKind.Traits, "SLA");
        var keywords = new ImportGroup(ImportGroupKind.Keywords);
        var other = new ImportGroup(ImportGroupKind.Other);
        var groups = new RuleGroupsViewModel([(sla, 3), (keywords, 2), (other, 1)]);
        var canImport = false;
        using var watching = groups.Choose.CanExecute.Subscribe(c => canImport = c);

        groups.Groups.Select(g => (g.Label, g.Rules, g.Picked)).ShouldBe([("SLA", 3, true), (Strings.ImportGroupKeywords, 2, true), (Strings.ImportGroupOther, 1, true)]);
        groups.Groups[1].Picked = false;
        groups.Choose.Execute().Wait().ShouldBe([sla, other], ignoreOrder: true);
        groups.Groups[0].Picked = false;
        groups.Groups[2].Picked = false;
        canImport.ShouldBeFalse();
        groups.Cancel.Execute().Wait().ShouldBeNull();
    }
}
