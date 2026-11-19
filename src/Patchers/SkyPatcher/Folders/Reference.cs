// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>reference.cpp: listed placed references, changed only at runtime when <c>[Features] iUpdateRefs</c> is on (main.cpp:1111-1114).</summary>
internal sealed class Reference : SkyPatcherFolder
{
    public override string Name => "reference";

    public override string Switch => "iEnableReferencePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["PlacedObject", "PlacedNpc"];

    public override string Filter => "filterByRefs";

    public override string? Feature => "iUpdateRefs";

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line) =>
        One(
            RuleFilters.All(new AnyOf([.. line.Forms(Filter).Select(f => new FormIs(f))]), new Negated(new AnyOf([.. line.Forms("filterByRefsExcluded").Select(f => new FormIs(f))]))),
            [.. Base(line), .. IsSwitchOn(line.Text.Value("disable")) ? [new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)] : Array.Empty<Change>()]);

    // reference.cpp:165-188: a bound object of a type it allows; another bound object is warned and skipped
    private static IEnumerable<Change> Base(SkyPatcherLineReader line)
    {
        if (line.Text.Value("replaceBaseObject") is not { } value)
        {
            return [];
        }
        if (!value.Contains('|', StringComparison.Ordinal))
        {
            // an editor ID resolves through the game's editor ID map, which the load order does not show
            return [new FrameworkAction(SkyPatcherFramework.Id, "replaceBaseObject", value)];
        }
        return SkyPatcherForms.Resolve(value, line.Modlist) is { } form && SkyPatcherReferenceBases.Types.Any(t => line.Modlist.IsRecordType(form, t) == true)
            ? [new SetLink(RecordLink.BaseObject, form)]
            : [];
    }

    // utility.cpp:282-286
    private static bool IsSwitchOn(string? value) =>
        value is not null && string.Concat(value.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant() is { Length: > 0 } on && on is not ("NONE" or "FALSE" or "NO" or "0" or "OFF");
}
