// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Lod.Skyrim;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs the helper on a computer that has no Vulkan driver, as far as it can tell.</summary>
public sealed class SkyrimLodWithoutGraphicsTests
{
    [Fact]
    public void ItSaysThatItCannotDraw()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Windows draws without a graphics card");
        using var tree = new TempTree();
        using (var request = File.Create(tree.Path("request")))
        {
            JsonSerializer.Serialize(request, new SkyrimLodRequest([], [], [], [], "", "", tree.Dir("output"), tree.Dir("trees"), [], new()), SkyrimLodRequestJson.Default.SkyrimLodRequest);
        }

        var (exit, _) = ToolProcess.Run(
            new(Path.Combine(AppContext.BaseDirectory, "PatchStudio.Lod.Helper"), ["skyrim", tree.Path("request"), tree.Path("reply")], tree.Dir("run"))
            {
                Environment = new Dictionary<string, string?> { ["VK_DRIVER_FILES"] = tree.Path("none.json"), ["DXVK_WSI_DRIVER"] = "XCB", [AppRuntime.Variable] = AppRuntime.Root },
            },
            cancel: TestContext.Current.CancellationToken);

        exit.ShouldBe(0);
        using var reply = File.OpenRead(tree.Path("reply"));
        JsonSerializer.Deserialize(reply, SkyrimLodReplyJson.Default.SkyrimLodReply)!.NoGraphics.ShouldBeTrue();
    }
}
