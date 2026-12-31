# Audits

Quality, security and housekeeping reviews of the plugin, its release tooling and CI. Repeat when the owner asks for a full review (the `repo-review` skill); record each one below, newest first.

## Checklist for a full review

The `repo-review` skill has the general steps. What's particular to this repo:

1. **Open pull requests and outdated packages:** `dotnet list package --outdated`, `(cd scripts && npm outdated)`, the actions' tags, and the versions set in the workflows (Node, reportgenerator). Jellyfin packages stay at the oldest supported version.
2. **Security:** `dotnet list package --vulnerable --include-transitive`, `(cd scripts && npm audit)`, and CodeQL (`csharp`, `javascript` and `actions` security-and-quality suites). The plugin only reads public pages and has no credentials; nothing it parses is trusted (HTML, addresses it follows, images it downloads, text it stores). Code and secret scanning alerts: ask the owner for their titles.
3. **Tests and build:** `dotnet build -c Release`, `dotnet test -c Release -p:CollectCoverage=true` (100% line and branch), `(cd scripts && npm test)`, and the live-site tests (the weekly workflow's run, when the session can't reach fanedit.org).
4. **It loads and works in real servers:** the oldest supported Jellyfin and the newest. The released file's references must not be newer than `targetAbi`.
5. **fanedit.org's pages:** new pages saved by [circulon/fanedit-provider](https://github.com/circulon/fanedit-provider) and changes to its `fanedit_org.py`; every value its tests expect from a page should be read here too. Update the fixtures and parsing when the site changes. Its challenge solver isn't something to copy (see `CLAUDE.md`).
6. **Jellyfin:** releases since the last review and what's on its main branch for plugins (`MediaBrowser.Controller/Providers`, `MediaBrowser.Common/Plugins`, `Emby.Server.Implementations/Plugins`).
7. **Speed:** `IFDB_BENCHMARK=1 dotnet test -c Release --filter PerformanceTests --logger "console;verbosity=detailed"`, and the package's size. Compare with the last review's figures.
8. **The settings page** in Jellyfin's web client: light and dark, narrow, keyboard only, axe-core.
9. **`jellyfin-10.11`:** which of the fixes users of 1.x need too.

## 2026-11-02: repo workflow applied

- Added `CLAUDE.md`, `docs/development.md` (moved from the README's Development section), `CONTRIBUTING.md` and this file.
- `CHANGELOG.md` now keeps the next release's notes under `## [Unreleased]` (was `## [2.0.1] - Unreleased`) with `### Internal` for changes users don't see (was "Behind the scenes"); no entry text changed. `scripts/changelog.js pending` gives the expected version's section or `[Unreleased]`, for dev builds and packaging.
- CI requires a dated section only for pull requests into `main` (and on `main`), so an undated release can no longer merge, where before it failed only after the merge.
- Earlier the same day: the `CI passed` gate job and `persist-credentials: false`.
