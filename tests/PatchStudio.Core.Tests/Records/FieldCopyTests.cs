// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

/// <summary>Fields copied from one version of a record to another.</summary>
public sealed class FieldCopyTests
{
    private static readonly FormKey Key = FormKey.Factory("000800:Test.esp");

    [Fact]
    public void AFieldWithAPartForMenAndOneForWomenIsCopiedWhole()
    {
        var source = new ArmorAddon(Key, SkyrimRelease.SkyrimSE)
        {
            WorldModel = new GenderedItem<Model?>(new Model { File = "m.nif", AlternateTextures = [new AlternateTexture { Name = "A", Index = 1 }] }, new Model { File = "f.nif" }),
            EditorID = "Source",
        };
        var target = new ArmorAddon(Key, SkyrimRelease.SkyrimSE) { WorldModel = new GenderedItem<Model?>(new Model { File = "old.nif" }, null), EditorID = "Target" };

        FieldCopy.CopyIn(target, source, ["WorldModel"]);

        FieldCopy.Differing(target, source).ShouldBe(["EditorID"]);
        (target.WorldModel!.Male!.AlternateTextures!.Single().Name, target.WorldModel.Female!.File.GivenPath).ShouldBe(("A", "f.nif"));
    }

    [Fact]
    public void EveryFieldOfEveryRecordTypeCanBeCopied()
    {
        var registrations = new[] { typeof(SkyrimMod), typeof(Mutagen.Bethesda.Fallout4.Fallout4Mod) }.SelectMany(m => m.Assembly.GetTypes())
            .Where(t => t is { IsAbstract: false, IsClass: true } && typeof(IMajorRecord).IsAssignableFrom(t) && t.GetNestedType("TranslationMask") is not null).ToList();

        registrations.Count.ShouldBeGreaterThan(200);
        registrations.SelectMany(type =>
        {
            var (target, source) = (Make(type), Make(type));
            return type.GetNestedType("TranslationMask")!.GetFields().Select(f => f.Name).Where(n => n is not ("DefaultOn" or "OnOverall"))
                // has none until read from a plugin, and Mutagen copies it only when it has
                .Where(n => (type.Name, n) != ("Holotape", "Data"))
                .Select(f => (Field: $"{type.FullName}.{f}", Failed: Record.Exception(() => FieldCopy.CopyIn(target, source, [f])))).Where(f => f.Failed is not null)
                .Select(f => $"{f.Field}: {f.Failed!.GetBaseException().Message}");
        }).ShouldBeEmpty();
    }

    private static IMajorRecord Make(Type type) => (IMajorRecord)System.Activator.CreateInstance(
        type, Key, type.Assembly == typeof(SkyrimMod).Assembly ? SkyrimRelease.SkyrimSE : Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4)!;
}
