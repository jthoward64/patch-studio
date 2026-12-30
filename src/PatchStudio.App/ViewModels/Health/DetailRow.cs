// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.RestoredFields;

namespace PatchStudio.ViewModels.Health;

/// <summary>What is wrong with one thing a finding is about, in words.</summary>
/// <param name="Mark">What fixing it does to the record: + gives it something, - takes something out, • anything else.</param>
/// <param name="Text">The words.</param>
/// <param name="Code">The rule as its file has it; null or empty for none.</param>
internal sealed record DetailRow(string Mark, string Text, string? Code = null)
{
    private const string Gains = "+";

    private const string Loses = "-";

    private const string Other = "•";

    public bool IsGain => Mark == Gains;

    public bool IsLoss => Mark == Loses;

    /// <summary>Why each of a framework's lines is not reproduced, a row a reason with the lines under it.</summary>
    /// <param name="unread">The lines.</param>
    /// <param name="text">A line as its file has it.</param>
    public static IReadOnlyList<SubjectRowViewModel> Reasons(FrameworkLinesUnread unread, Func<RuleSource, string> text) =>
    [
        .. unread.Reasons.Select(r => new SubjectRowViewModel(
            Punctuation.Qualified(Punctuation.Sentence(r.Text), r.Lines.Count), [.. r.Lines.Select(l => new DetailRow(Other, l.ToString(), text(l)))])),
    ];

    /// <param name="detail">The detail.</param>
    /// <param name="formName">A form's name.</param>
    public static DetailRow Of(SubjectDetail detail, Func<FormKey, string> formName) => detail switch
    {
        EntryDropped entry => new(Gains, Formats.Format(Formats.HealthDetailDropped, formName(entry.Form), entry.Plugin.FileName)),
        EntryKept entry => new(Loses, Formats.Format(Formats.HealthDetailKept, formName(entry.Form), entry.Plugin.FileName)),
        EntriesDiffer => new(Other, Strings.HealthDetailEntriesDiffer),
        FieldReverted reverted => new(Other, Of(reverted.Field, formName)),
        TargetMissing missing => new(Other, Formats.Format(Formats.HealthDetailMissing, missing.Target)),
    };

    /// <summary>The forms the detail's words name; one no plugin gives has no name.</summary>
    public static IEnumerable<FormKey> Forms(SubjectDetail detail) => detail switch
    {
        EntryDropped entry => [entry.Form],
        EntryKept entry => [entry.Form],
        EntriesDiffer or TargetMissing => [],
        FieldReverted { Field: var field } => Forms(field.Now).Concat(Forms(field.Restored)),
    };

    private static IEnumerable<FormKey> Forms(object? value) => value switch
    {
        FormKey form => [form],
        string => [],
        IEnumerable list => list.Cast<object?>().SelectMany(Forms),
        _ => [],
    };

    private static string Of(RegressedField field, Func<FormKey, string> formName)
    {
        if (field.Restored is IEnumerable and not string && Lost(field) is { Count: > 0 } lost)
        {
            return Formats.Format(Formats.HealthDetailListField, field.Label, RestoredFieldText.Value(lost, formName), field.Setter.FileName);
        }
        var (now, restored) = (RestoredFieldText.Value(field.Now, formName), RestoredFieldText.Value(field.Restored, formName));
        // a value of several parts has no words of its own to tell it by
        return now == restored
            ? Formats.Format(Formats.HealthDetailField, field.Label, field.Setter.FileName)
            : Formats.Format(Formats.HealthDetailFieldValue, field.Label, now, restored, field.Setter.FileName);
    }

    // the forms the restored list has and the winner's lacks
    private static List<FormKey> Lost(RegressedField field) => [.. Forms(field.Restored).Except(Forms(field.Now))];
}
