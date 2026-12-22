// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder;
using PatchStudio.VirtualFolder.Helper.Fuse;
using Shouldly;

namespace PatchStudio.Core.Tests.VirtualFolder;

public sealed class SpellingsTests
{
    private readonly Entry _data = new(1, "Data", null, null, folder: true, original: true);
    private readonly Entry _textures = new(2, "Textures", null, null, folder: true, original: true);

    [Fact]
    public void AChangeUnderTheOnlySpellingTheKernelWasToldNeedsNoNotice()
    {
        var spellings = new Spellings();
        spellings.Told(_data, 5, "new.esp");
        spellings.Told(_data, 5, "new.esp");

        spellings.Changed(_data, 5, "new.esp").ShouldBeFalse();
        spellings.Changed(_data, 5, "never.esp").ShouldBeFalse();
    }

    [Fact]
    public void AChangeUnderAnotherSpellingOfTheNameOrItsFolderNeedsOne()
    {
        var spellings = new Spellings();
        spellings.Told(_data, 5, "new.esp");
        spellings.Told(_textures, 6, "a.dds");

        spellings.Changed(_data, 5, "New.esp").ShouldBeTrue();
        spellings.Changed(_textures, 7, "a.dds").ShouldBeTrue();
        spellings.Changed(_data, 5, "a.dds").ShouldBeFalse();
    }

    [Fact]
    public void TwoSpellingsToldMeanANoticeForAChangeUnderEither()
    {
        var spellings = new Spellings();
        spellings.Told(_data, 5, "new.esp");
        spellings.Told(_data, 5, "NEW.ESP");

        spellings.Changed(_data, 5, "new.esp").ShouldBeTrue();
        spellings.Changed(_data, 5, "NEW.ESP").ShouldBeTrue();
    }

    [Fact]
    public void OnceForgottenOnlyWhatIsToldAfterCounts()
    {
        var spellings = new Spellings();
        spellings.Told(_data, 5, "new.esp");

        spellings.Forget();
        spellings.Told(_data, 5, "NEW.ESP");

        spellings.Changed(_data, 5, "NEW.ESP").ShouldBeFalse();
        spellings.Changed(_data, 5, "new.esp").ShouldBeTrue();
    }

    [Fact]
    public void EveryChangeIsCounted()
    {
        var spellings = new Spellings();

        spellings.Changed(_data, 5, "a.esp");
        spellings.Changed(_textures, 6, "b.dds");

        spellings.Changes.ShouldBe(2);
    }
}
