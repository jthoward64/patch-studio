// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

internal sealed partial class RulesView : UserControl
{
    private IDisposable? _asking;

    public RulesView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            _asking?.Dispose();
            _asking = (DataContext as RulesViewModel)?.AskRule.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new RuleEditorWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true)));
        };
    }
}
