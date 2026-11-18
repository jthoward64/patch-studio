// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Flm;

/// <summary>The forms FormList Manipulator adds to form lists from the configs installed.</summary>
/// <remarks>Forms are looked up, by editor ID among others, only when a form list is first expanded. The lists' contents are
/// those plugins leave; additions to them by the project or by earlier frameworks are not seen.</remarks>
public sealed class FlmRuntimeLayer : IRuntimeLayer
{
    private readonly FlmConfig _config;
    private readonly Lazy<IReadOnlyList<Rule>> _rules;
    private readonly Lazy<IReadOnlyDictionary<FormKey, RuntimeEdit[]>> _added;

    internal FlmRuntimeLayer(FlmConfig config, IModlistContext modlist)
    {
        _config = config;
        _rules = new(() => FlmRules.Resolve(config, modlist));
        _added = new(() => FlmSimulation.Run(_rules.Value, modlist));
    }

    public RuntimeLayerInfo Info { get; } = new(
        "FormList Manipulator (FLM)", new HashSet<Type> { typeof(AddToFormList) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "FormListManipulator.dll"),
        "Forms FormList Manipulator adds to form lists from the _FLM.ini files installed");

    public IReadOnlyList<string> Problems => _config.Problems;

    /// <summary>The installed configs as rules, in the order FLM applies them.</summary>
    internal IReadOnlyList<Rule> Rules => _rules.Value;

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
        record.RecordType == "FormList" && _config.Entries.Count > 0 && _added.Value.TryGetValue(record.FormKey, out var added) ? added : [];
}
