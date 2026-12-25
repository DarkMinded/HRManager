# Project versioning and compatibility

Every `HRManager.*` project has its own `major.minor.build` version defined in
[`versions.json`](versions.json). The file is the source of truth for:

- each project's current version;
- the exact versions of directly referenced projects that the project is built and
  tested against (`compatibility`).

`Directory.Build.props` imports the generated [`versions.props`](versions.props), so each
assembly receives the matching .NET `Version`/`AssemblyVersion`/`FileVersion` metadata.

## Version rules

- `major`: breaking change to the project's contract/API.
- `minor`: backward-compatible feature or contract change.
- `build`: internal change, bug fix, or dependency sync (default when bumping).

## Commands

```bash
./scripts/version.sh show                              # table of versions and compatibility
./scripts/version.sh check                             # validate manifest, props, and project references
./scripts/version.sh bump HRManager.Domain             # increment build (x.y.z -> x.y.(z+1))
./scripts/version.sh bump --minor HRManager.Application
./scripts/version.sh bump --major HRManager.Domain
./scripts/version.sh sync                              # refresh compatibility pins after reference changes
```

When related changes touch more than one project, bump them in the same command so the
compatibility map records the paired versions:

```bash
./scripts/version.sh bump HRManager.Domain HRManager.Application
```

`bump` increments the requested projects and updates every project's `compatibility` map to
the current versions of its direct project references. Commit `versioning/versions.json` and
`versioning/versions.props` together with the code change.
