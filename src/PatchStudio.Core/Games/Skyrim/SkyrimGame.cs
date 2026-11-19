// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Games.Skyrim;

internal sealed class SkyrimGame : IGame
{
    public GameCategory Category => GameCategory.Skyrim;

    public IRecordReader Reader { get; } = new SkyrimRecordReader();

    public IRecordMutator Mutator { get; } = new SkyrimRecordMutator();

    public bool Owns(IMajorRecordGetter record) => record is ISkyrimMajorRecordGetter;
}
