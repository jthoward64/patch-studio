// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>The animation type of a weapon each naming rule names, the first in the load order's weapons; read once, when first asked.</summary>
internal sealed class FisWeaponAnimations(IModlistContext modlist)
{
    private readonly Lazy<Dictionary<FormKey, string>> _byRule = new(() =>
    {
        var byRule = new Dictionary<FormKey, string>();
        foreach (var form in modlist.FormsOf("Weapon") ?? [])
        {
            if (modlist.Record(form, "Weapon") is { Record: IWeaponGetter weapon } found && LoadOrderRecords.Of(found).Link(RecordLink.InstanceNamingRule) is { } rule)
            {
                byRule.TryAdd(rule, weapon.AnimationType.ToString());
            }
        }
        return byRule;
    });

    public string? Of(FormKey rule) => _byRule.Value.GetValueOrDefault(rule);
}
