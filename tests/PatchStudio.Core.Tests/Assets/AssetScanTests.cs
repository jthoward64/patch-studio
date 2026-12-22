// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.Text;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class AssetScanTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void AModsMaterialsAreReportedForTheirFormatBlendingAndMissingTexturesAndTheGamesOwnAreNot()
    {
        Give("mod", "Textures/here_d.dds", Dds(4, 4));
        Give("game/Data", "Materials/own.bgsm", Material("BGSM", 20));
        Give("mod", "Materials/fine.bgsm", Material("BGSM", 2, blend: true, decal: true, "here_d.dds", @"Data\Textures\HERE_d.dds", "", "shared.tga"));
        Give("mod", "Materials/json.bgsm", "\uFEFF \n{ }"u8.ToArray());
        Give("mod", "Materials/noise.bgsm", "nothing"u8.ToArray());
        Give("mod", "Materials/later.bgem", Material("BGEM", 20));
        Give("mod", "Materials/blend.bgsm", Material("BGSM", 2, blend: true));
        Give("mod", "Materials/VltNullForSwap.bgsm", Material("BGSM", 2, blend: true));
        Give("mod", "Materials/effect.bgem", Material("BGEM", 2, blend: true));
        // the last slot is read too; a name without its extension is not found though the .dds is there
        Give("mod", "Materials/missing.bgsm", Material("BGSM", 2, textures: ["here_d", "", "", "", "", "", "", "", "gone.dds"]));

        Modlist().AssetFaults().Select(f => (f.Problem, f.File, f.Mod, string.Join(' ', f.Details))).ShouldBe(
        [
            (AssetProblem.BlendWithoutDecal, "Materials/blend.bgsm", "mod", ""),
            (AssetProblem.JsonMaterial, "Materials/json.bgsm", "mod", ""),
            (AssetProblem.LaterMaterial, "Materials/later.bgem", "mod", "20"),
            (AssetProblem.MissingTexture, "Materials/missing.bgsm", "mod", "textures/here_d textures/gone.dds"),
        ]);
    }

    [Fact]
    public void ATexturesSizeIsCheckedLooseAndInBothKindsOfArchiveWhenCompressedOrACubemap()
    {
        Give("mod", "Textures/fine.dds", Dds(8, 2));
        Give("mod", "Textures/odd.dds", Dds(1023, 512));
        Give("mod", "Textures/plain.dds", Dds(1023, 512, fourCc: null));
        Give("mod", "Textures/empty.dds", Dds(0, 4));
        Give("mod", "Textures/huge.dds", Dds(4, 16388, fourCc: null));
        TestBa2.Write(_tree.Path("mod/Fallout4 - Packed.ba2"), [("Textures/general.dds", Dds(6, 4))]);
        TestBa2.WriteTextures(_tree.Path("mod/Fallout4 - Textures.ba2"), [("Textures/packed.dds", 10, 8, 71, 1, new byte[64]), ("Textures/packedplain.dds", 10, 8, 87, 1, new byte[320])]);

        Modlist().AssetFaults().Select(f => (f.Problem, f.File, f.Details.Single())).ShouldBe(
        [
            (AssetProblem.TextureSize, "Textures/empty.dds", "0x4"),
            (AssetProblem.TextureSize, "Textures/general.dds", "6x4"),
            (AssetProblem.TextureSize, "Textures/huge.dds", "4x16388"),
            (AssetProblem.TextureSize, "Textures/odd.dds", "1023x512"),
            (AssetProblem.TextureSize, "Textures/packed.dds", "10x8"),
        ]);
    }

    [Fact]
    public void ACubemapWhoseFlagsWereWrittenOverTheWrongFieldOrThatListsTooFewFacesIsDamaged()
    {
        const uint Cube = 0x200, Faces = 0xFC00;
        Give("mod", "Textures/good_e.dds", Dds(8, 8, caps2: Cube | Faces, faces: 6));
        Give("mod", "Textures/misplaced_e.dds", Dds(8, 8, caps: Cube | Faces, faces: 6));
        Give("mod", "Textures/oneface_e.dds", Dds(8, 8, caps: Cube | Faces));
        Give("mod", "Textures/fewer_e.dds", Dds(8, 8, caps2: Cube | 0x400));
        Give("mod", "Textures/extended_e.dds", Dds(8, 8, "DX10", caps: Cube | Faces, faces: 6));
        Give("mod", "Textures/extendedgood_e.dds", Dds(8, 8, "DX10", caps2: Cube | Faces, faces: 6));

        Modlist().AssetFaults().Select(f => (f.Problem, f.File)).ShouldBe(
        [
            (AssetProblem.DamagedCubemap, "Textures/extended_e.dds"),
            (AssetProblem.DamagedCubemap, "Textures/fewer_e.dds"),
            (AssetProblem.DamagedCubemap, "Textures/misplaced_e.dds"),
        ]);
    }

    [Fact]
    public void AFilesModAndChecksumAreItsWinnersAndRecordedAsReadsOfIt()
    {
        Give("game/Data", "Scripts/a.pex", "x"u8.ToArray());
        Give("game/Data", "Scripts/b.pex", "x"u8.ToArray());
        Give("mod", "Scripts/a.pex", "123456789"u8.ToArray());
        var recorder = new InputRecorder(Modlist());

        (recorder.ModOf("scripts/A.pex"), recorder.Checksum("scripts/A.pex")).ShouldBe(("mod", 0xCBF43926u));
        recorder.ModOf("Scripts/b.pex").ShouldBeNull();
        (recorder.ModOf("Scripts/c.pex"), recorder.Checksum("Scripts/c.pex")).ShouldBe((null, null));
        recorder.Read.Files.ShouldBe(["scripts/A.pex", "Scripts/b.pex", "Scripts/c.pex"], ignoreOrder: true);

        recorder.AssetFaults().ShouldBeEmpty();
        recorder.Read.Listings.ShouldBe(["materials", "textures"], ignoreOrder: true);
    }

    [Fact]
    public void ADllsVersionIsItsWinnersAndRecordedAsAReadOfIt()
    {
        Give("game/Data", "SKSE/Plugins/a.dll", TestDll.Executable(new Version(1, 1, 0, 0)));
        Give("mod", "SKSE/Plugins/a.dll", TestDll.Executable(new Version(3, 4, 1, 0)));
        Give("mod", "SKSE/Plugins/bare.dll", TestDll.Executable(null));
        var recorder = new InputRecorder(Modlist());

        recorder.FileVersion("skse/plugins/A.dll").ShouldBe(new Version(3, 4, 1, 0));
        recorder.FileVersion("SKSE/Plugins/bare.dll").ShouldBeNull();
        recorder.FileVersion("SKSE/Plugins/none.dll").ShouldBeNull();
        recorder.Read.Files.ShouldBe(["skse/plugins/A.dll", "SKSE/Plugins/bare.dll", "SKSE/Plugins/none.dll"], ignoreOrder: true);
    }

    private ModlistContext Modlist()
    {
        _tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(_tree.Path("game/Data/Fallout4.esm"));
        _tree.File("plugins.txt", "*Fallout4.esm\n");
        var data = GameData.Load(new DataSource(
            GameRelease.Fallout4,
            [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance), new(DataLayerKind.Mod, _tree.Path("mod"), new ModMetadata("mod"), IdentityMap.Instance)],
            _tree.Path("plugins.txt"), [], []));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        return new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
    }

    private void Give(string layer, string path, byte[] content)
    {
        _tree.Dir($"{layer}/{Path.GetDirectoryName(path)}");
        File.WriteAllBytes(_tree.Path($"{layer}/{path}"), content);
    }

    // one mip level, BC1 unless asked; no four-character code gives 32-bit colour
    private static byte[] Dds(int width, int height, string? fourCc = "DXT1", uint caps = 0x1000, uint caps2 = 0, int faces = 1)
    {
        var header = new byte[fourCc == "DX10" ? 148 : 128];
        void Set(int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(at), value);
        "DDS "u8.CopyTo(header);
        Set(4, 124);
        Set(12, (uint)height);
        Set(16, (uint)width);
        Set(28, 1);
        Set(80, fourCc is null ? 0x40u : 0x4u);
        Set(88, fourCc is null ? 32u : 0u);
        Encoding.ASCII.GetBytes(fourCc ?? "\0\0\0\0").CopyTo(header, 84);
        Set(108, caps);
        Set(112, caps2);
        if (fourCc == "DX10")
        {
            Set(128, 71);
            Set(132, 3);
            Set(136, 4);
            Set(140, 1);
        }
        return [.. header, .. new byte[fourCc is null ? 0 : (width + 3) / 4 * ((height + 3) / 4) * 8 * faces]];
    }

    private static byte[] Material(string magic, uint version, bool blend = false, bool decal = false, params string[] textures)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes(magic));
        writer.Write(version);
        writer.Write(new byte[24]);
        writer.Write(blend);
        writer.Write(blend ? 6u : 0u);
        writer.Write(blend ? 7u : 0u);
        writer.Write(new byte[2 + 4]);
        writer.Write(decal);
        writer.Write(new byte[3 + 6]);
        writer.Write(new byte[version < 10 ? 5 : 1]);
        writer.Write(new byte[version >= 6 ? 2 : 1]);
        for (var i = 0; i < (magic == "BGEM" ? 5 : 9); i++)
        {
            var bytes = Encoding.UTF8.GetBytes(textures.ElementAtOrDefault(i) is { Length: > 0 } name ? name + "\0" : "\0");
            writer.Write((uint)bytes.Length);
            writer.Write(bytes);
        }
        return stream.ToArray();
    }
}
