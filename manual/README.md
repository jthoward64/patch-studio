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
