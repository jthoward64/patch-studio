// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Lod.Helper;

// <file with a Fallout4LodRequest> <file for the LodReply>; what it says as it goes is on the standard output, see BuildLod.h
if (args is not [var asked, var told])
{
    return 2;
}
Fallout4LodRequest request;
using (var file = File.OpenRead(asked))
{
    request = JsonSerializer.Deserialize(file, Fallout4LodRequestJson.Default.Fallout4LodRequest)!;
}
var reply = Native.Build(request);
using (var file = File.Create(told))
{
    JsonSerializer.Serialize(file, reply, LodReplyJson.Default.LodReply);
}
return 0;
