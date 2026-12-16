// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class InstalledReadsTests
{
    private readonly TestModlist _modlist = new(GameRelease.SkyrimSE) { Installs = true };

    public InstalledReadsTests() => _modlist.Files["a_KID.ini"] = "Keyword = MagicDamageFire|Armor";

    [Fact]
    public void AReadStillHeldIsSharedAndOneNothingHoldsAnyMoreIsLetGo()
    {
        var held = Read("held");

        Read("held").ShouldBeSameAs(held);
        var dropped = Dropped("dropped");
        Collect();
        dropped.IsAlive.ShouldBeFalse();
        Read("held").ShouldBeSameAs(held);
    }

    [Fact]
    public void ReadsForEverOtherContextsLeaveOnlyThoseStillHeld()
    {
        var held = Read("held");
        for (var i = 0; i < 5000; i++)
        {
            Read($"passing {i}");
            if (i % 500 == 0)
            {
                Collect();
            }
        }

        Read("held").ShouldBeSameAs(held);
        InstalledReads.Count(_modlist).ShouldBeLessThan(2000);
    }

    private object Read(string context) => InstalledReads.Of(_modlist, "a_KID.ini", "test", context, () => new object());

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference Dropped(string context) => new(Read(context));

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
