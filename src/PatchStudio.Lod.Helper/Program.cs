// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using PatchStudio.Lod.Helper;
using PatchStudio.Lod.Skyrim;

// <fallout4 or skyrim> <file with its request> <file for its reply>; what it says as it goes is on the standard output, see BuildLod.h and BuildSkyrimLod.h
return args switch
{
    ["fallout4", var asked, var told] => Answer(asked, Fallout4LodRequestJson.Default.Fallout4LodRequest, Native.Build, told, LodReplyJson.Default.LodReply),
    ["skyrim", var asked, var told] => Answer(asked, SkyrimLodRequestJson.Default.SkyrimLodRequest, SkyrimLod.Build, told, SkyrimLodReplyJson.Default.SkyrimLodReply),
    _ => 2,
};

static int Answer<TRequest, TReply>(string asked, JsonTypeInfo<TRequest> request, Func<TRequest, TReply> build, string told, JsonTypeInfo<TReply> reply)
{
    TRequest read;
    using (var file = File.OpenRead(asked))
    {
        read = JsonSerializer.Deserialize(file, request)!;
    }
    var made = build(read);
    using (var file = File.Create(told))
    {
        JsonSerializer.Serialize(file, made, reply);
    }
    return 0;
}
