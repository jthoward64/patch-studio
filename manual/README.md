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

It builds `Shots/`, opens the app's main window over a made-up modlist in a virtual KWin and writes one PNG per shot.
It needs `kwin_wayland`, `dbus-run-session` and a systemd user session. `Shots/Shot.cs` lists the shots.

The sample outfit's meshes are those of `tests/assets/`, which may be redistributed as test data only, so images showing
them are not to be published.
