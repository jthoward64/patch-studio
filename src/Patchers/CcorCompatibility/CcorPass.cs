// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>A recipe's conditions as the script goes through it: those it had, and those it adds, each seen by the next test.</summary>
internal sealed class CcorPass
{
    private const string GetGlobalValue = "GetGlobalValue";

    private readonly CcorGlobals _globals;

    // each condition as the script reads it: its function and what it names, joined
    private readonly List<string> _shown;

    public CcorPass(IRecordContext recipe, CcorGlobals globals)
    {
        _globals = globals;
        Recipe = recipe;
        _shown = [.. (recipe.Conditions ?? []).Select(c => Shown(c.Function, c.Parameter, c.Global, c.Reference))];
    }

    public IRecordContext Recipe { get; }

    /// <summary>What the pass adds, in the order the script adds it.</summary>
    public List<Change> Changes { get; } = [];

    /// <summary>Whether no condition shows the text, in any case.</summary>
    public bool NotHas(string text) => !_shown.Any(s => s.Contains(text, StringComparison.OrdinalIgnoreCase));

    /// <summary>The recipe's editor ID holds the text, in any case.</summary>
    public bool E(string text) => Recipe.EditorId?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>The global equal to 1, put first (agvc).</summary>
    public void Global(string editorId)
    {
        if (_globals.Of(editorId) is { } global)
        {
            Add(new RecordCondition(GetGlobalValue, global, "EqualTo", 1), first: true);
        }
    }

    /// <summary>Learning off, or the item's learning global up to what smithing needs, added last (algvc).</summary>
    public void Learning(string editorId)
    {
        if (_globals.Of("CCO_LearningEnabled") is not { } enabled)
        {
            return;
        }
        Add(new RecordCondition(GetGlobalValue, enabled, "EqualTo", 0, Or: true), first: false);
        if (_globals.Of("CCO_LearningRequiredtoSmith") is { } required && _globals.Of(editorId) is { } learned)
        {
            Add(new RecordCondition(GetGlobalValue, learned, "GreaterThanOrEqualTo", null, required), first: false);
        }
    }

    /// <summary>The option off, or before 6 or from 21 o'clock, added last (adanc).</summary>
    public void DaedricAtNight()
    {
        if (_globals.Of("CCO_OptionCraftDaedricOnlyAtNight") is not { } option)
        {
            return;
        }
        Add(new RecordCondition(GetGlobalValue, option, "EqualTo", 0, Or: true), first: false);
        Add(new RecordCondition("GetCurrentTime", null, "LessThanOrEqualTo", 6, Or: true), first: false);
        Add(new RecordCondition("GetCurrentTime", null, "GreaterThanOrEqualTo", 21, Or: true), first: false);
    }

    /// <summary>CCOR's mod supported option equal to 1, put first (cmcs).</summary>
    public void Supported() => Global("CCO_MODSupported");

    /// <summary>The Skyforge option equal to 1, ORed and put first (exclsky).</summary>
    public void SkyforgeOnly()
    {
        if (_globals.Of("CCO_CategoryForgeMaterialOR_Skyforge") is { } skyforge)
        {
            Add(new RecordCondition(GetGlobalValue, skyforge, "EqualTo", 1, Or: true), first: true);
        }
    }

    private void Add(RecordCondition condition, bool first)
    {
        Changes.Add(new AddCondition(condition, first));
        _shown.Add(Shown(condition.Function, condition.Parameter, condition.Global, condition.Reference));
    }

    private string Shown(string function, FormKey? parameter, FormKey? global, FormKey? reference) =>
        string.Join(';', new[] { parameter, global, reference }.OfType<FormKey>().Select(_globals.EditorIdOf).Prepend(function));
}
