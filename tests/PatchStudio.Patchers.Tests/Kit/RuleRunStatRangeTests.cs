// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class RuleRunStatRangeTests
{
    [Fact]
    public void EachStatsRangeComesBackOnceWithTheRuleThatLastSetIt()
    {
        var mod = new Fallout4Mod(ModKey.FromFileName("Raiders.esp"), Fallout4Release.Fallout4);
        var modlist = new TestModlist(GameRelease.Fallout4, mod);
        var npc = modlist.Context(mod.Npcs.AddNew("Raider"));
        var (all, raiders) = (new RuleSource("SCOURGE/01_Fallout4.yaml", 3), new RuleSource("SCOURGE/Raiders.yaml", 7));
        var run = new RuleRun(npc, modlist);

        run.Apply([new SetStatRange(NpcStat.Health, new StatRange(50, 80)), new SetStatRange(NpcStat.Scale, new StatRange(0.9, 1.1))], all);
        run.Apply([new SetStatRange(NpcStat.Health, new StatRange(90, 120, 0.7))], raiders);

        run.Edits().ShouldBe(
            [
                new RuntimeEdit(new Edit(npc.FormKey, new SetStatRange(NpcStat.Health, new StatRange(90, 120, 0.7))), raiders),
                new RuntimeEdit(new Edit(npc.FormKey, new SetStatRange(NpcStat.Scale, new StatRange(0.9, 1.1))), all),
            ],
            ignoreOrder: true);
    }
}
