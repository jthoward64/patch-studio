// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class FnMatchTests
{
    [Theory]
    [InlineData("d3dx9_42.dll", "D3DX9_42.DLL", true)]
    [InlineData("d3dx9_42.dll", "d3dx9_42.dll.bak", false)]
    [InlineData("d3dx9_42.dll", "xd3dx9_42.dll", false)]
    [InlineData("a.b", "axb", false)]
    [InlineData("skse64_1*.dll", "skse64_1_6_640.dll", true)]
    [InlineData("skse64_1*.dll", "skse64_1.dll", true)]
    [InlineData("skse64_1*.dll", "skse64_loader.exe", false)]
    [InlineData("*", "", true)]
    [InlineData("*a*b", "xaYb", true)]
    [InlineData("*a*b", "xaYbc", false)]
    [InlineData("*ab", "aab", true)]
    [InlineData("a?c", "aBc", true)]
    [InlineData("a?c", "ac", false)]
    [InlineData("[ab]x", "Bx", true)]
    [InlineData("[ab]x", "cx", false)]
    [InlineData("[!ab]x", "cx", true)]
    [InlineData("[!ab]x", "Ax", false)]
    [InlineData("[a-c]x", "Bx", true)]
    [InlineData("[a-c]x", "dx", false)]
    [InlineData("[]]x", "]x", true)]
    [InlineData("a[b", "a[b", true)]
    [InlineData("a[b", "ab", false)]
    public void MatchesWholeNamesInAnyCaseAsFnmatchDoes(string pattern, string name, bool matches) =>
        FnMatch.Compile(pattern).IsMatch(name).ShouldBe(matches);
}
