// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class PatcherLogTests
{
    [Fact]
    public void EachPatchersOpeningAndTheFilesItReadsAreLoggedUnderItsName()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        modlist.Files["Armory_KID.ini"] = "Keyword = ArmorHeavy|Armor";
        var tag = new FakeTrait("tag", _ => []);
        IPatcher[] patchers = [new Reading(new FakePatcher("reader", [tag])), new Declining("absent", "Needs SkyUI"), new Throwing("broken")];

        var (sessions, logged) = GlobalLog.Capture(() => PatcherSessions.Open(patchers, modlist).WithLayersRead());

        sessions.Sessions.Select(s => s.Patcher.Id).ShouldBe(["reader"]);
        logged.ShouldContain("dbug Patchers.reader: Read Armory_KID.ini");
        logged.ShouldContain("trce Patchers.reader: Looked for Missing_KID.ini, which is not there");
        logged.ShouldContain("trce Patchers.reader: Checked for Armory_KID.ini: True");
        logged.ShouldContain("trce Patchers.reader: Listed the files under ");
        logged.ShouldMatch(@"dbug Patchers: reader opened in \d+ ms offering 1 Traits, 0 Recipes, 0 writers, 0 previews and 0 importers");
        logged.ShouldContain("info Patchers: absent does not apply: Needs SkyUI");
        logged.ShouldContain("warn Patchers: broken failed to open: Failed { Message = shattered }");
    }

    private sealed class Reading(FakePatcher patcher) : IPatcher
    {
        public PatcherManifest Manifest => patcher.Manifest;

        public PatcherOpening Open(IModlistContext modlist, ILogger log)
        {
            foreach (var file in modlist.FilesUnder("").ToList())
            {
                modlist.FileExists(file).ShouldBeTrue();
                using var read = modlist.OpenFile(file);
            }
            modlist.OpenFile("Missing_KID.ini").ShouldBeNull();
            return patcher.Open(modlist, log);
        }
    }

    private sealed class Declining(string id, string reason) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.NotOpened(reason);
    }

    private sealed class Throwing(string id) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, ILogger log) => throw new InvalidOperationException("shattered");
    }
}
