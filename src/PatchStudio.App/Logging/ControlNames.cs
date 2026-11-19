// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Windows.Input;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace PatchStudio.Logging;

/// <summary>Names controls for the log: their type, what they show and the command they run.</summary>
internal static class ControlNames
{
    /// <returns>Such as <c>MenuItem 'Save' (MainWindowViewModel.SaveProject)</c>.</returns>
    public static string Of(Control control)
    {
        var label = Label(control);
        var name = label is null ? control.GetType().Name : $"{control.GetType().Name} '{label}'";
        return CommandOf(control) is { } command ? $"{name} ({command})" : name;
    }

    /// <summary>The nearest of PatchStudio's own views or windows holding the control, by type; else the window it is in.</summary>
    public static string ViewOf(Control control) =>
        (control.GetSelfAndLogicalAncestors().FirstOrDefault(Own) ?? control.GetSelfAndVisualAncestors().FirstOrDefault(Own) ?? TopLevel.GetTopLevel(control))?.GetType().Name ?? "?";

    private static bool Own(object o) => o is UserControl or Window && o.GetType().Namespace?.StartsWith("PatchStudio", StringComparison.Ordinal) == true;

    private static string? Label(Control control) =>
        AutomationProperties.GetName(control) is { Length: > 0 } automation ? automation
        : Text(control switch
        {
            HeaderedSelectingItemsControl h => h.Header,
            HeaderedContentControl h => h.Header,
            ContentControl c => c.Content,
            _ => null,
        })
        ?? Text(ToolTip.GetTip(control))
        ?? (control.Name is { Length: > 0 } name ? name : null);

    private static string? Text(object? content) => content switch
    {
        string { Length: > 0 } s => s,
        TextBlock { Text: { Length: > 0 } t } => t,
        _ => null,
    };

    /// <summary>The property of the control's data context the command came from; its type alone when none holds it.</summary>
    private static string? CommandOf(Control control)
    {
        var command = control switch
        {
            Button b => b.Command,
            MenuItem m => m.Command,
            _ => null,
        };
        if (command is null)
        {
            return null;
        }
        if (control.DataContext is { } context)
        {
            var property = context.GetType().GetProperties()
                .Where(p => typeof(ICommand).IsAssignableFrom(p.PropertyType) && p.GetIndexParameters().Length == 0)
                .FirstOrDefault(p => ReferenceEquals(p.GetValue(context), command));
            if (property is not null)
            {
                return $"{context.GetType().Name}.{property.Name}";
            }
        }
        return command.GetType().Name;
    }
}
