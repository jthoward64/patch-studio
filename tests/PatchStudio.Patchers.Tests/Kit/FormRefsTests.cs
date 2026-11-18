// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class FormRefsTests
{
    [Fact]
    public void TheGamesOwnMastersAreItsFiveBasePlugins() =>
        Implicits.Get(GameRelease.SkyrimSE).Listings.Select(k => k.FileName.String)
            .ShouldBe(["Skyrim.esm", "Update.esm", "Dawnguard.esm", "HearthFires.esm", "Dragonborn.esm"]);

    [Fact]
    public void ResolvesARuntimeFormIdOnlyWithinTheGamesOwnMastersAsTheyLoad()
    {
        var modlist = Modlist("Skyrim.esm", "Dawnguard.esm", "Mod.esp");

        FormRefs.Runtime(0x0010F75A, modlist).ShouldBe(new FormKey(ModKey.FromFileName("Skyrim.esm"), 0x10F75A));
        FormRefs.Runtime(0x01000800, modlist).ShouldBe(new FormKey(ModKey.FromFileName("Dawnguard.esm"), 0x800));
        FormRefs.Runtime(0x02000800, modlist).ShouldBeNull();
        FormRefs.Runtime(0xFE000800, modlist).ShouldBeNull();
    }

    private static TestModlist Modlist(params string[] plugins) =>
        new(GameRelease.SkyrimSE, [.. plugins.Select(p => new SkyrimMod(ModKey.FromFileName(p), SkyrimRelease.SkyrimSE))]);
}
