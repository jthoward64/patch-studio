// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>The New Gentleman: whether armors cover or reveal, as its keywords, its ini lines and its runtime check of armors.</summary>
public sealed class TngPatcher() : GamePatcher(TngFramework.Identity, GameCategory.Skyrim)
{
    public override RuleFilePlaces? RuleFilePlaces => TngFramework.Places;

    private const string Group = "TNG";

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        if (TngFramework.Active(modlist) is not { } plugin)
        {
            return Openings.Needs("The New Gentleman");
        }
        IReadOnlyList<ITrait> traits =
        [
            .. TngStatus.All.Select(s => new KeywordTrait(
                new TraitInfo(s.EditorId, s.Name, Punctuation.Qualified(s.Description, s.EditorId), Strings.Category, Group, Group: Group),
                new KeywordForm(s.Keyword(plugin)),
                ItemTypes.Armor,
                [.. TngStatus.All.Where(o => o != s).Select(o => (KeywordRef)new KeywordForm(o.Keyword(plugin)))])),
        ];
        return PatcherOpening.Opened(new PatcherSession(traits, writers: [new TngWriter(plugin)], runtimeLayers: () => [new TngRuntimeLayer(modlist, plugin, TngInis.Read(modlist))], layout: KeywordLayout.Build(traits, help: (_, section) => section is null ? Strings.Help : null)));
    }
}
