// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using Shouldly;

namespace PatchStudio.Tests.Patchers;

public sealed class SharedKitTests
{
    private const string Name = "PatchStudio.Patchers.Kit";

    /// <summary>The Kit each patcher runs with, as its entry class derives from it.</summary>
    private static IEnumerable<Assembly> Kits() => BuiltPatchers.All.Select(p =>
    {
        var type = p.GetType().BaseType;
        while (type is not null && type.Assembly.GetName().Name != Name)
        {
            type = type.BaseType;
        }
        return type.ShouldNotBeNull($"{p.Manifest.Id} does not derive from the Kit").Assembly;
    });

    [Fact]
    public void EveryPatcherRunsWithTheHostsKit() =>
        AssemblyLoadContext.GetLoadContext(Kits().Distinct().ShouldHaveSingleItem()).ShouldBe(AssemblyLoadContext.Default);

    [Fact]
    public void TheHostsKitHasItsTranslations() =>
        Kits().First().GetSatelliteAssembly(CultureInfo.GetCultureInfo("fr")).GetName().Name.ShouldBe(Name + ".resources");
}
