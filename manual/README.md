# Manual

The user manual, built as a site with DocFX. From the repository root:

```sh
dotnet tool restore
dotnet docfx manual/docfx.json --warningsAsErrors
```

The site is written to `manual/_site`. Add `--serve` to read it at <http://localhost:8080>.

- `getting-started/`, `how-to/`, `reference/` and `patchers/` are the tabs along the top; each folder's `toc.yml` is its
  sidebar.
- A patcher's page is named by the patcher's ID, `patchers/<id>.md`, and titled with its name in the app.

## Screenshots

```sh
manual/shots.sh FOLDER [SHOT...]
```

It builds `Shots/`, opens the app's main window in a virtual KWin and writes one lossless WebP per shot. It needs
`kwin_wayland`, `dbus-run-session`, `ffmpeg` and a systemd user session. `Shots/Shot.cs` lists the shots.

The modlists are Mod Organizer 2 instances written to a temporary folder: made-up mods (`SkyrimSample.cs`,
`FalloutSample.cs`) over the real games. The games' files are not in the repository, so link each game's `Data` folder,
from an installation without mods in it:

```sh
mkdir -p manual/games manual/mods
ln -s "/path/to/Skyrim Special Edition/Data" manual/games/skyrimse
ln -s "/path/to/Fallout 4/Data" manual/games/fallout4
```

Only the games' own plugins and archives are read from there. Some shots also need real mods, which `LinkedMod.cs`
lists with their pages and versions: link each one's extracted folder under `manual/mods/` by the name given there. A
shot whose mod is missing fails and says which; the others are still taken. Copies work as well as links, and git
ignores both folders.

Menus and flyouts open inside the window, so that a shot of it includes them. Two runs on one machine give the same
pixels; another machine's fonts may not.

A shot can outline controls, number them, in order or by the step of the page that uses them, and crop to them
(`stage.Marks`). It marks the controls themselves, wherever the
layout puts them, and fails when one does not show.
