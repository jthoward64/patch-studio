// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Rules;

public sealed class RuleHashTests
{
    private static readonly FormKey Cuirass = FormKey.Factory("000800:Base.esm");
    private static readonly FormKey Helmet = FormKey.Factory("000801:Base.esm");

    private static AnyOf Forms(params FormKey[] forms) => new([.. forms.Select(f => new FormIs(f))]);

    [Fact]
    public void ARuleCopiedWithAnotherFilterAfterHashingHashesAndComparesAsOneBuiltWithIt()
    {
        var hashed = new Rule(Forms(Cuirass), [new SetName("Plate")]);
        _ = hashed.GetHashCode();

        var copy = hashed with { Filter = Forms(Cuirass, Helmet) };
        var built = new Rule(Forms(Cuirass, Helmet), [new SetName("Plate")]);

        copy.GetHashCode().ShouldBe(built.GetHashCode());
        copy.ShouldBe(built);
        copy.ShouldNotBe(hashed);
        new HashSet<Rule> { hashed, built }.Contains(copy).ShouldBeTrue();
    }

    [Fact]
    public void ARuleCopiedWithOtherChangesOrSourceAfterHashingHashesAsOneBuiltWithThem()
    {
        var hashed = new Rule(Forms(Cuirass), [new SetName("Plate")]);
        _ = hashed.GetHashCode();

        (hashed with { Changes = [new SetName("Mail")] }).GetHashCode().ShouldBe(new Rule(Forms(Cuirass), [new SetName("Mail")]).GetHashCode());
        (hashed with { Source = new RuleSource("SKSE/x.ini", 3) }).GetHashCode()
            .ShouldBe(new Rule(Forms(Cuirass), [new SetName("Plate")], new RuleSource("SKSE/x.ini", 3)).GetHashCode());
    }

    [Fact]
    public void FiltersCopiedWithOtherFiltersAfterHashingHashAndCompareAsOnesBuiltWithThem()
    {
        var any = Forms(Cuirass);
        var all = new AllOf([new FormIs(Cuirass)]);
        _ = (any.GetHashCode(), all.GetHashCode());

        var anyCopy = any with { Filters = [new FormIs(Helmet)] };
        var allCopy = all with { Filters = [new FormIs(Helmet)] };

        anyCopy.GetHashCode().ShouldBe(Forms(Helmet).GetHashCode());
        anyCopy.ShouldBe(Forms(Helmet));
        anyCopy.ShouldNotBe(any);
        allCopy.GetHashCode().ShouldBe(new AllOf([new FormIs(Helmet)]).GetHashCode());
        allCopy.ShouldBe(new AllOf([new FormIs(Helmet)]));
        allCopy.ShouldNotBe(all);
    }

    [Fact]
    public void ARuleHashesAndComparesTheSameBeforeAndAfterItsHashIsWorkedOut()
    {
        var fresh = new Rule(new AllOf([Forms(Cuirass, Helmet), new RecordTypeIs("Armor")]), [new SetName("Plate")]);
        var hashed = new Rule(new AllOf([Forms(Cuirass, Helmet), new RecordTypeIs("Armor")]), [new SetName("Plate")]);
        var first = hashed.GetHashCode();

        hashed.GetHashCode().ShouldBe(first);
        fresh.ShouldBe(hashed);
        hashed.ShouldBe(fresh);
        fresh.GetHashCode().ShouldBe(first);
        new Rule(new Negated(Forms(Cuirass)), [new SetName("Plate")]).ShouldNotBe(new Rule(new Negated(Forms(Helmet)), [new SetName("Plate")]));
    }
}
