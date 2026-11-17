// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.Views.Traits;

internal sealed partial class TraitsView : UserControl
{
    public TraitsView()
    {
        InitializeComponent();
        // a field set by hand takes what was typed once the user leaves it, as well as on Enter
        AddHandler(LostFocusEvent, (_, e) =>
        {
            if (e.Source is TextBox { DataContext: RecordFieldViewModel field })
            {
                field.Commit.Execute().Subscribe(_ => { }, _ => { });
            }
        }, RoutingStrategies.Bubble);
    }
}
