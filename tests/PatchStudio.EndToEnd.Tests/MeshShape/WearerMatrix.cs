// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.EndToEnd.Tests.MeshShape;

internal static class WearerMatrix
{
    /// <summary>Every body on every skeleton, as vendored folder names.</summary>
    public static TheoryData<string, string> Of(string[] bodies, string[] skeletons)
    {
        var data = new TheoryData<string, string>();
        foreach (var body in bodies)
        {
            foreach (var skeleton in skeletons)
            {
                data.Add(body, skeleton);
            }
        }
        return data;
    }
}
