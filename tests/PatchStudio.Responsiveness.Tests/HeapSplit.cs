// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reflection;
using System.Text;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>What the live heap gives back as parts of an open project are let go in turn, the Traits panel's own caches first, then each field of
/// the project's view; it leaves the project unusable, so it ends a run.</summary>
internal static class HeapSplit
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static string Of(ProjectViewModel project)
    {
        var text = new StringBuilder("\nheap given back as parts of the project are let go (MB given back, MB left):\n");
        var heap = Live();
        text.Append(CultureInfo.InvariantCulture, $"  held at the start: {heap}\n");
        void Let(string what, Action release)
        {
            release();
            var now = Live();
            text.Append(CultureInfo.InvariantCulture, $"  {what}: {heap - now}, {now}\n");
            heap = now;
        }
        var traits = project.SelectionTraits!.Traits;
        foreach (var field in new[] { "_states", "_rows", "_knownRows", "_knownGroups", "_layouts", "_held", "_facts", "_traitIcons", "_branchIcons", "_records", "_suggested" })
        {
            Let($"Traits panel {field}", () => Clear(traits, field));
        }
        Let("Traits panel disposed", () => project.SelectionTraits!.Dispose());
        foreach (var field in Walk(project.GetType()))
        {
            Let($"project {field.Name}", () => Clear(project, field.Name));
        }
        return text.ToString();
    }

    private static IEnumerable<FieldInfo> Walk(Type type)
    {
        for (var at = type; at is not null && at != typeof(object); at = at.BaseType)
        {
            foreach (var field in at.GetFields(Fields).Where(f => !f.FieldType.IsValueType && !f.IsInitOnly))
            {
                yield return field;
            }
            foreach (var field in at.GetFields(Fields).Where(f => !f.FieldType.IsValueType && f.IsInitOnly))
            {
                yield return field;
            }
        }
    }

    // empties a collection the field holds, else sets the field to null
    private static void Clear(object owner, string name)
    {
        for (var type = owner.GetType(); type is not null; type = type.BaseType)
        {
            if (type.GetField(name, Fields) is not { } field)
            {
                continue;
            }
            var value = field.GetValue(owner);
            if (value?.GetType().GetMethod("Clear", Type.EmptyTypes) is { } clear && !value.GetType().IsArray)
            {
                clear.Invoke(value, null);
            }
            else if (!field.FieldType.IsValueType)
            {
                field.SetValue(owner, null);
            }
            return;
        }
    }

    private static long Live()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return GC.GetTotalMemory(false) / (1024 * 1024);
    }
}
