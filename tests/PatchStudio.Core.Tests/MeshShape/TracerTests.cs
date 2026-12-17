// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ILGPU.Runtime;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class TracerTests
{
    [Fact]
    public void WithACudaDeviceNoOpenClDriverIsLoaded()
    {
        var device = Tracer.Open(null);
        try
        {
            Assert.SkipUnless(device.Accelerator.AcceleratorType == AcceleratorType.Cuda, "no CUDA device");
            File.ReadAllText("/proc/self/maps").ShouldNotContain("OpenCL");
        }
        finally
        {
            device.Accelerator.Dispose();
            device.Context.Dispose();
        }
    }

    [Fact]
    public void TheProcessorCastsWhenAskedFor()
    {
        var device = Tracer.Open("cpu");
        try
        {
            device.Accelerator.AcceleratorType.ShouldBe(AcceleratorType.CPU);
        }
        finally
        {
            device.Accelerator.Dispose();
            device.Context.Dispose();
        }
    }
}
