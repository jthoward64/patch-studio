// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;
using PatchStudio.Core.Modlists.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Games;

public sealed class PeVersionTests
{
    [Fact]
    public void ReadsTheFileVersionFromTheVersionResourceAndNothingFromAFileWithoutOne()
    {
        using var tree = new TempTree();
        File.WriteAllBytes(tree.Path("Fallout4.exe"), Pe(new VersionResource(1, 11, 240, 3)));
        File.WriteAllBytes(tree.Path("Bare.exe"), Pe(null));
        tree.File("Text.exe", "not a program");

        PeVersion.Of(tree.Path("Fallout4.exe")).ShouldBe(new Version(1, 11, 240, 3));
        PeVersion.Of(tree.Path("Bare.exe")).ShouldBeNull();
        PeVersion.Of(tree.Path("Text.exe")).ShouldBeNull();
    }

    private static byte[] Pe(ResourceSectionBuilder? resources)
    {
        var metadata = new MetadataBuilder();
        metadata.AddModule(0, metadata.GetOrAddString("Test.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssembly(metadata.GetOrAddString("Test"), new Version(1, 0), default, default, 0, AssemblyHashAlgorithm.None);
        var pe = new ManagedPEBuilder(PEHeaderBuilder.CreateLibraryHeader(), new MetadataRootBuilder(metadata), new BlobBuilder(), nativeResources: resources);
        var blob = new BlobBuilder();
        pe.Serialize(blob);
        return blob.ToArray();
    }

    // a resource tree as Windows lays it out: type 16 (version), then a name, then a language, then the data entry and VS_VERSIONINFO
    private sealed class VersionResource(int major, int minor, int build, int revision) : ResourceSectionBuilder
    {
        protected override void Serialize(BlobBuilder builder, SectionLocation location)
        {
            void Directory(uint id, uint offset)
            {
                builder.WriteBytes(0, 12);
                builder.WriteUInt16(0);
                builder.WriteUInt16(1);
                builder.WriteUInt32(id);
                builder.WriteUInt32(offset);
            }
            Directory(16, 0x8000_0000 | 24);
            Directory(1, 0x8000_0000 | 48);
            Directory(1033, 72);
            builder.WriteUInt32((uint)location.RelativeVirtualAddress + 88);
            builder.WriteUInt32(92);
            builder.WriteUInt64(0);
            builder.WriteUInt16(92);
            builder.WriteUInt16(52);
            builder.WriteUInt16(0);
            builder.WriteBytes(Encoding.Unicode.GetBytes("VS_VERSION_INFO\0"));
            builder.WriteUInt16(0);
            builder.WriteUInt32(0xFEEF_04BD);
            builder.WriteUInt32(0x0001_0000);
            builder.WriteUInt32((uint)((major << 16) | minor));
            builder.WriteUInt32((uint)((build << 16) | revision));
            builder.WriteBytes(0, 36);
        }
    }
}
