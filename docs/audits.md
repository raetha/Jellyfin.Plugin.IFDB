# Audits

Quality, security and housekeeping reviews of the plugin, its release tooling and CI. Repeat when the owner asks for a full review (the `repo-review` skill); record each one below, newest first.

## Checklist for a full review

The `repo-review` skill has the general steps. What's particular to this repo:

1. **Open pull requests and outdated packages:** `dotnet list package --outdated`, `(cd scripts && npm outdated)`, the actions' tags, and the versions set in the workflows (Node, reportgenerator). Jellyfin packages stay at the oldest supported version.
2. **Security:** `dotnet list package --vulnerable --include-transitive`, `(cd scripts && npm audit)`, and CodeQL (`csharp`, `javascript` and `actions` security-and-quality suites). The plugin only reads public pages and has no credentials; nothing it parses is trusted (HTML, addresses it follows, images it downloads, text it stores). Code and secret scanning alerts: ask the owner for their titles.
3. **Tests and build:** `dotnet build -c Release`, `dotnet test -c Release -p:CollectCoverage=true` (100% line and branch), `(cd scripts && npm test)`, and the live-site tests (the weekly workflow's run, when the session can't reach fanedit.org).
4. **It loads and works in real servers:** CI runs the package in the oldest supported Jellyfin and the newest (`scripts/server-check.js`). Check that it still does, and that what it checks is still what matters.
5. **fanedit.org's pages:** new pages saved by [circulon/fanedit-provider](https://github.com/circulon/fanedit-provider) and changes to its `fanedit_org.py`; every value its tests expect from a page should be read here too. Update the fixtures and parsing when the site changes. Its challenge solver isn't something to copy (see `CLAUDE.md`).
6. **Jellyfin:** releases since the last review and what's on its main branch for plugins (`MediaBrowser.Controller/Providers`, `MediaBrowser.Common/Plugins`, `Emby.Server.Implementations/Plugins`).
7. **Speed:** `IFDB_BENCHMARK=1 dotnet test -c Release --filter PerformanceTests --logger "console;verbosity=detailed"`, and the package's size. Compare with the last review's figures.
8. **The settings page** in Jellyfin's web client: light and dark, narrow, keyboard only, axe-core.
9. **`jellyfin-10.11`:** which of the fixes users of 1.x need too.

## 2027-01-01: full review for 2.1.0

Every step of the `repo-review` skill, on the whole repository, the day after the last one. What changed since 2.0.1: readable titles, the identical title settling a tie, the intention in overviews, `docs/cloudflare.md`, and the server check in CI.

| Step | Outcome |
|---|---|
| 1. Pull requests, outdated packages | None open, nothing outdated: every action is at its newest tag and its pin is that tag's commit, and NuGet and npm list only the Jellyfin packages, which are held on purpose |
| 2. Security | Done. No vulnerable packages or open Dependabot alerts. CodeQL 2.27.7 (security-and-quality) finds no security problem in the plugin; the `compatibility.yaml` finding is the known false positive, and the one in `generate-manifest.js` is a local file only the release job touches. The new field goes through the same text cleaning as the others |
| 3. Correctness | Fixed: CI on `dev` failed twice since 2.0.1, both times because of the new server check and not the plugin. It was fixed once before this review, and again in it (below). 100% line and branch coverage. Eight parts of the new code were broken one at a time; a test failed for seven, and the eighth got one |
| 4. Tests and tooling | Done. The fixtures already had the Intention field as the real pages do. The parser read it from all nine approved pages saved by fanedit-provider; the three unapproved ones don't show the field |
| 5. Performance | Done: 19 ms to read an entry page, 40 ms to read and rank 200 results, on another machine than last time (18 and 34). The plugin is 110 KB. Requests per movie are unchanged |
| 6. Quality bar | 100% coverage and analyzers as errors, both kept. Jellyfin has no quality scale for plugins |
| 7. Upstream projects | Done. Jellyfin 12.4 is still the newest, and its main branch has no plugin or provider change since the last review. fanedit-provider hasn't changed either |
| 8. Translations | Not applicable: Jellyfin has no translation system for plugins |
| 9. Documentation | Done: README, guide, `CLAUDE.md`, settings help and changelog say what the code does now |
| 10. Leftovers | None in the code. The branches `try/jellyfin-settings-page`, `try/live-check` and two of Dependabot's are finished and can be deleted |
| 11. Design | Done, no change proposed |
| 12. As users run it | Done. Jellyfin 12.0 and 12.4 load the package and show the intention in a movie's overview. The settings page in 12.4: axe-core finds nothing at 320, 360 and 1280 pixels, in light and dark; nothing overflows, at 200% text size either; all fields are reached in order by keyboard, and saving, refusing and failing work. Not tried with a real screen reader. No open issues |
| 13. `repo-workflow` | Done, no new differences. The `manifest` branch is protected now, so GitHub's code scanning runs on it, and fails because it holds no code: for the owner to change, harmless until then |
| 14. Release review | 2.1.0 is right (new features, nothing breaks), version fields agree, the notes read as release notes |
| 15. Record | This section |

**The server check.** Jellyfin drops a request for a library scan while another is running (`LibraryManager.StartScanInBackground`), and a new server starts one by itself. When the two met, the check's library was never scanned and it gave up after a minute, without the plugin being asked anything. It now asks again whenever Jellyfin is idle and the movie isn't there. Repeated 16 times each on GitHub's runners with Jellyfin 12.4, the new check passed every time, and the old one failed the same way again.

**For the owner to decide:** one of the saved pages (Ransom) has a sentence in invisible text, "This fanedit listing courtesy of Fanedit.org", at the end of several fields. Jellyfin shows it, and now once more with the intention. It's the site's own credit, so it was left in.

**`jellyfin-10.11`** gets none of this: it only takes fixes.

## 2026-12-31: full review

Every step of the `repo-review` skill, on the whole repository at 2.0.1's development state. Pull requests 16 and 17.

| Step | Outcome |
|---|---|
| 1. Pull requests, outdated packages | Fixed. Dependabot's four pull requests are in, with everything else outdated: xUnit 3, StyleCop.Analyzers 1.3, TimeProvider.Testing 11, setup-node 7.2, setup-dotnet 6.1, reportgenerator 5.6.5, Node 26. Nothing is held back except the Jellyfin packages, on purpose |
| 2. Security | Fixed: hidden and nested HTML in scraped text, images redirecting to local addresses. No open Dependabot alerts, no vulnerable packages. CodeQL run locally: no security findings in the plugin; one in `compatibility.yaml` (checks out a branch it names itself) is a false positive |
| 3. Correctness | Fixed. The plugin was built with Jellyfin 12.4's packages, so 12.0 to 12.3 refused it. 100% line and branch coverage; eight fixes were reverted one at a time and a test failed for each. CI on `dev` was green for every push since 2.0.0 |
| 4. Tests and tooling | Fixed. The test pages were written by hand and hid parsing bugs; they now follow 13 real pages saved by circulon/fanedit-provider, and the parser reads every value its tests expect from those |
| 5. Performance | Done, benchmark added: 18 ms to read an entry page, 34 ms to read and rank 200 results (150 KB pages). The plugin is 108 KB plus 174 KB for HtmlAgilityPack. Requests per new movie: one search, one entry, its images |
| 6. Quality bar | 100% coverage and analyzers as errors, both kept. Jellyfin has no quality scale for plugins |
| 7. Upstream projects | Done. Jellyfin 12.0 to 12.4: nothing the plugin uses changed. Its main branch (13) changes settings types the plugin doesn't touch. fanedit-provider now passes Cloudflare with a challenge solver, which this plugin doesn't copy |
| 8. Translations | Not applicable: Jellyfin has no translation system for plugins, and the settings page and log are the only text |
| 9. Documentation | Fixed: README, guide, `CLAUDE.md`, changelog, notices, settings help text and comments |
| 10. Leftovers | Fixed: overlapping test files merged, a home-made skip attribute replaced by xUnit's own |
| 11. Design | Done, no change proposed. The parser and the client are the two large files and each does one job |
| 12. As users run it | Done, see below |
| 13. `repo-workflow` | Fixed, see below |
| 14. Release review | Done except the release itself: 2.0.1 is right (fixes only), version fields agree, the notes read as release notes |
| 15. Record | This section |

**In real servers.** The official Jellyfin 12.0.0 and 12.4.0 images, with a stand-in for fanedit.org serving the test pages: the plugin loads, is offered as metadata and image provider, matches a file by name, and fills in title, year, critic rating, genres, tags, fan editor, trailers, IFDB id and link, poster, backdrop, thumbnail and the NFO file. Identify lists its results. Version 2.0.0 is refused by 12.0.0, as reported.

**The settings page** in Jellyfin 12.4's web client (Chromium): axe-core finds nothing at 320, 360 and 1280 pixels, in light and dark; nothing overflows there, at 200% text size or in forced colors; every field is reached in order with the keyboard and shows focus; changing a field saves nothing until Save; a value out of range is refused, a blank number keeps the old one, and a server error is shown. Not tried with a real screen reader.

**The real fanedit.org** answers the first request from an address and challenges the next, 1 or 15 seconds later (seen in the weekly checks since December 21, and tried twice for this review). So the new parser has read one real search page, and the entry page was last read by the live test on December 28. The rest is only known from the saved pages. The plugin now pauses for 15 minutes after a block, as the owner asked.

**`repo-workflow` differences found:** dev builds were numbered by workflow run and published for docs changes too (now counted, and only for what's installed); no test over the workflows (added); `dev` wasn't reset after a release from a release branch (now is); values pasted into scripts (now through the environment); hard-wrapped Markdown (reflowed). Dev builds are numbered from the latest release and not as `-dev.<n>`, because Jellyfin only orders four plain numbers, and releases go into a plugin repository manifest: the skill's Jellyfin notes ask for both.

**`jellyfin-10.11` needs the same fixes.** 1.11.0 was built with 10.11.11 and doesn't load on 10.11.0. With `dev`'s plugin code and tests, `net9.0` and the 10.11.0 packages, all tests pass and a real 10.11.0 server scans a movie with the same result as 12. They were released as 1.11.1 the same day.

**Set aside:**
- Refusing local addresses when connecting, not only by name: a public name that points at a private address, or a redirect, is still contacted (its answer is thrown away). Needs its own HTTP handler, for a site that would have to be hostile.
- A page with elements nested 50,000 deep takes most of a minute to parse. No real page comes near that.
- Cached pages stay in memory until they're replaced: at most about 30 MB in a long scan.

## 2026-11-02: repo workflow applied

- Added `CLAUDE.md`, `docs/development.md` (moved from the README's Development section), `CONTRIBUTING.md` and this file.
- `CHANGELOG.md` now keeps the next release's notes under `## [Unreleased]` (was `## [2.0.1] - Unreleased`) with `### Internal` for changes users don't see (was "Behind the scenes"); no entry text changed. `scripts/changelog.js pending` gives the expected version's section or `[Unreleased]`, for dev builds and packaging.
- CI requires a dated section only for pull requests into `main` (and on `main`), so an undated release can no longer merge, where before it failed only after the merge.
- Earlier the same day: the `CI passed` gate job and `persist-credentials: false`.
