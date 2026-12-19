// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A runtime framework a patcher reproduces, and what is installed for it.</summary>
/// <param name="Name">What the user sees, such as the framework's name.</param>
/// <param name="Dll">Its DLL's data folder path, such as <c>SKSE/Plugins/po3_KeywordItemDistributor.dll</c>.</param>
/// <param name="Rules">How many rules are installed for it.</param>
/// <param name="RuleFiles">The data folder paths of the files those rules are read from.</param>
public sealed record RuntimeFramework(string Name, string Dll, int Rules, IReadOnlyList<string> RuleFiles);
