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

It builds `Shots/`, opens the app's main window over a made-up modlist in a virtual KWin and writes one lossless
WebP per shot. It needs `kwin_wayland`, `dbus-run-session`, `ffmpeg` and a systemd user session. `Shots/Shot.cs` lists
the shots.

Menus and flyouts open inside the window, so that a shot of it includes them. Two runs on one machine give the same
pixels; another machine's fonts may not.

A shot can outline controls, number them and crop to them (`stage.Marks`). It marks the controls themselves, wherever the
layout puts them, and fails when one does not show.
