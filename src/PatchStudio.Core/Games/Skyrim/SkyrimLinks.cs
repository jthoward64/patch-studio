// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Access;

namespace PatchStudio.Core.Games.Skyrim;

internal static class SkyrimLinks
{
    public static readonly LinkTable Table = Build();

    private static LinkTable Build()
    {
        var table = new LinkTable();
        table.Of<IPlacedObjectGetter, IPlacedObject>().Add(RecordLink.BaseObject, p => p.Base.FormKeyNullable, (p, v) => p.Base.SetTo(v));
        table.Of<IPlacedNpcGetter, IPlacedNpc>().Add(RecordLink.BaseObject, p => p.Base.FormKeyNullable, (p, v) => p.Base.SetTo(v));
        table.Of<ICellGetter, ICell>()
            .Add(RecordLink.Location, c => c.Location.FormKeyNullable, (c, v) => c.Location.SetTo(v))
            .Add(RecordLink.LightingTemplate, c => c.LightingTemplate.FormKeyNullable, (c, v) => c.LightingTemplate.SetTo(v))
            .Add(RecordLink.ImageSpace, c => c.ImageSpace.FormKeyNullable, (c, v) => c.ImageSpace.SetTo(v))
            .Add(RecordLink.Music, c => c.Music.FormKeyNullable, (c, v) => c.Music.SetTo(v))
            .Add(RecordLink.AcousticSpace, c => c.AcousticSpace.FormKeyNullable, (c, v) => c.AcousticSpace.SetTo(v))
            .Add(RecordLink.EncounterZone, c => c.EncounterZone.FormKeyNullable, (c, v) => c.EncounterZone.SetTo(v))
            .Add(RecordLink.SkyRegion, c => c.SkyAndWeatherFromRegion.FormKeyNullable, (c, v) => c.SkyAndWeatherFromRegion.SetTo(v));
        table.Of<ILeveledItemGetter, ILeveledItem>().Add(RecordLink.ChanceGlobal, l => l.Global.FormKeyNullable, (l, v) => l.Global.SetTo(v));
        table.Of<ILeveledNpcGetter, ILeveledNpc>().Add(RecordLink.ChanceGlobal, l => l.Global.FormKeyNullable, (l, v) => l.Global.SetTo(v));
        table.Of<IAmmunitionGetter, IAmmunition>().Add(RecordLink.Projectile, a => a.Projectile.FormKeyNullable, (a, v) => a.Projectile.SetTo(v ?? FormKey.Null));
        table.Of<ILocationGetter, ILocation>().Add(RecordLink.ParentLocation, l => l.ParentLocation.FormKeyNullable, (l, v) => l.ParentLocation.SetTo(v));
        table.Of<IConstructibleObjectGetter, IConstructibleObject>()
            .Add(RecordLink.WorkbenchKeyword, r => r.WorkbenchKeyword.FormKeyNullable, (r, v) => r.WorkbenchKeyword.SetTo(v))
            .Add(RecordLink.CreatedObject, r => r.CreatedObject.FormKeyNullable, (r, v) => r.CreatedObject.SetTo(v));
        table.Of<IArmorGetter, IArmor>().Add(RecordLink.Race, a => a.Race.FormKeyNullable);
        table.Of<INpcGetter, INpc>()
            .Add(RecordLink.DeathItem, n => n.DeathItem.FormKeyNullable, (n, v) => n.DeathItem.SetTo(v))
            .Add(RecordLink.Race, n => n.Race.FormKeyNullable, (n, v) => n.Race.SetTo(v ?? FormKey.Null))
            .Add(RecordLink.Class, n => n.Class.FormKeyNullable, (n, v) => n.Class.SetTo(v ?? FormKey.Null))
            .Add(RecordLink.CombatStyle, n => n.CombatStyle.FormKeyNullable, (n, v) => n.CombatStyle.SetTo(v))
            .Add(RecordLink.DefaultOutfit, n => n.DefaultOutfit.FormKeyNullable, (n, v) => n.DefaultOutfit.SetTo(v))
            .Add(RecordLink.SleepOutfit, n => n.SleepingOutfit.FormKeyNullable, (n, v) => n.SleepingOutfit.SetTo(v))
            .Add(RecordLink.VoiceType, n => n.Voice.FormKeyNullable, (n, v) => n.Voice.SetTo(v))
            .Add(RecordLink.Skin, n => n.WornArmor.FormKeyNullable, (n, v) => n.WornArmor.SetTo(v))
            .Add(RecordLink.Template, n => n.Template.FormKeyNullable, (n, v) => n.Template.SetTo(v));
        table.Of<IWorldspaceGetter, IWorldspace>().Add(RecordLink.ParentWorldspace, w => w.Parent?.Worldspace.FormKeyNullable);
        return table;
    }
}
