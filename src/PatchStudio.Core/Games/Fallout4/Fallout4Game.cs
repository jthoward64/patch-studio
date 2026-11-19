// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4Game : IGame
{
    public GameCategory Category => GameCategory.Fallout4;

    public IRecordReader Reader { get; } = new Fallout4RecordReader();

    public IRecordMutator Mutator { get; } = new Fallout4RecordMutator();

    public bool Owns(IMajorRecordGetter record) => record is IFallout4MajorRecordGetter;
}
