# Changelog

All notable changes to the IFDB plugin. Each version's section here becomes its release notes on GitHub and in Jellyfin's plugin catalog.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/). Jellyfin shows them with a fourth `.0` (2.0.0 is `2.0.0.0`). Development builds use the fourth number as a build number since the latest release (`2.0.0.12` is build 12 since 2.0.0) and are published in a separate plugin repository.

## [Unreleased]

## [2.1.0] - 2027-01-01

Titles read the way they're normally written, more movies are matched by themselves, and the overview says what the fan editor set out to do. Movies already in your library get the new titles and overviews the next time their metadata is replaced (**Refresh metadata** → **Replace all metadata**).

### Added
- The overview includes the fan editor's intention, between the synopsis and the changes. The setting that adds the changes covers both. Unapproved fanedits don't have this field.

### Changed
- Titles that fanedit.org lists as "Dark Knight, The" are shown as "The Dark Knight", in the library and in Identify. Only a "The", "A" or "An" at the very end is moved.
- When several fanedits match a title perfectly and the movie's year doesn't settle it, the one with the identical title is picked, so "Heat" is no longer held up by "Heat: Redux". That needs exactly one identical title, and not one from a different year than the movie's. Anything less clear is still left to Identify.

### Internal
- The ways to get through fanedit.org's Cloudflare check are written down in [docs/cloudflare.md](https://github.com/raetha/Jellyfin.Plugin.IFDB/blob/main/docs/cloudflare.md). The plugin uses none of them.
- CI runs the packaged plugin in the oldest and newest supported Jellyfin servers, where it has to load and identify a movie. Nothing can be released without that.

## [2.0.1] - 2026-12-31

fanedit.org still answers nearly all of the plugin's requests with a bot check it can't pass (see the known issue under 2.0.0), so most of the fixes below only show once it lets metadata tools through. The first one matters now: without it, the plugin doesn't load on some servers.

### Changed
- When fanedit.org blocks a request, the plugin leaves it alone for 15 minutes. Before, a library scan kept asking for every movie and was refused each time.
- Updated the HtmlAgilityPack page-parsing library to 1.13.

### Fixed
- **The plugin loads on every Jellyfin 12 server.** Version 2.0.0 was offered to all of them but only loaded on 12.4 or newer; on 12.0 to 12.3 Jellyfin marked it as not supported.
- Trusted Reviewer ratings are read again. fanedit.org doesn't show how many reviews they come from, and the plugin took that as no rating.
- Pictures from a fanedit's photo gallery are found again. Printable disc covers are listed after the posters, so Jellyfin doesn't pick one by itself.
- Unapproved fanedits get their synopsis, running time and original title, which fanedit.org marks up differently for them. Their "Fanfix" and "Fanmix" types use the same tags as everyone else's "FanFix" and "FanMix".
- IMDb links typed with "Tt" or without the "tt", release dates like 10-29-2024 and trailers added as a whole YouTube link are understood.
- A short title no longer matches words it's only part of ("Heat" in "Theatrical"), the same installment written differently ("Rocky 5" and "Rocky V") counts as the same, and titles in other alphabets can match.
- When several fanedits match a title perfectly and none is from the movie's year, a weaker match from that year is no longer picked instead.
- Images are asked for only in formats the plugin accepts, so a site that offers AVIF doesn't get it refused.
- A very long description cut in the middle of an emoji could stop Jellyfin from writing the movie's NFO file.
- Failed requests are spaced out like the others, and an error from fanedit.org is never kept in the cache.
- The settings page can't mix up its fields with another plugin's, and shows an error instead of loading forever when the server can't be reached.

### Security
- HTML hidden inside other HTML, or behind invisible characters, is also removed from fanedit.org's text.
- An image whose address redirects to a local-network address is refused.

### Internal
- The plugin is built with the oldest Jellyfin it supports, and a test keeps it that way.
- The test pages have the structure of fanedit.org's real ones, compared with the pages saved by [circulon/fanedit-provider](https://github.com/circulon/fanedit-provider). Tests moved to xUnit 3, and a benchmark measures the work per movie.
- Every package version is exact, so a release can be rebuilt with the same ones. StyleCop.Analyzers 1.3 and newer test packages and GitHub Actions.
- Development builds are numbered from the latest release and count up one at a time (`2.0.0.25` is build 25 since 2.0.0), so each release counts as newer than the dev builds before it. Servers can keep the release and development repositories configured together. A change that isn't installed (docs, tests, CI) no longer publishes one.
- CI runs on every push, with a single `CI passed` check that gates releases, a fixed Ubuntu runner image, no workflow token on disk unless a job pushes with git, and tests for those rules.
- `dev` is also reset after a release made from a release branch.
- Release tags no longer start with "v" (`2.0.1`, not `v2.0.1`), like most projects; earlier releases keep their tags.
- The changelog keeps the next release's notes under `[Unreleased]` until the release pull request dates them, and a pull request into `main` can't merge without that date. New developer docs: `docs/development.md` (from the README), `CLAUDE.md`, `CONTRIBUTING.md` and `docs/audits.md`.
- The license names the copyright holder as Elias Hunt (raetha), and the third-party notices cover the title matching, page parsing and packaged library too.

## [1.11.1] - 2026-12-31

For Jellyfin 10.11, with the same changes as 2.0.1 above. It loads on every 10.11 server, where 1.11.0 needed 10.11.11. Jellyfin 12 servers are offered 2.0.1 instead.

## [2.0.0] - 2026-10-30

Requires Jellyfin 12. Servers still on Jellyfin 10.11 are offered version 1.11.0, which has the same fixes and features.

### Known issue
- **fanedit.org currently blocks the plugin.** Since October 2026 the site's Cloudflare bot protection refuses every automated request, whatever the network or User-Agent, and that affects the IFDB agents for Plex too. Until fanedit.org lets metadata tools through, searches and metadata refreshes fail with a "blocked the request" message in the log. This release brings the plugin up to date with the current site, so it will work as soon as access is allowed again.

### Added
- Smarter title matching that ignores punctuation, accents and word order, and tells "Episode I" from "Episode II". A fanedit is only matched automatically when there is one clear match; otherwise **Identify** lists the candidates, best first.
- You can paste a fanedit.org address (or the entry's id) into the IFDB field in **Identify** to pick an exact entry.
- More metadata: the fanedit's changes (editing details, cuts and additions) in the overview, fan editors credited as directors (or editors), original film titles, fanedit type and franchise as tags, YouTube trailers, and an IFDB link on the item's page.
- More images: cover art alongside the main image. Wide banners are offered as backdrops and thumbnails instead of being squeezed into posters.
- Optionally store the original film's IMDb id.
- A settings page (replacing placeholder options) for matching, metadata choices, and how the plugin talks to fanedit.org.
- A clear log message when fanedit.org's bot protection refuses requests, logged at most every 15 minutes during a scan. More detail (each request and search) is available at Debug log level; see the README's troubleshooting section.

### Changed
- Fanedits are now identified by their fanedit.org address (for example `m4s-the-hobbit-book-edit`) instead of a number. Items identified by version 1.10.11 keep working and switch over on their next metadata refresh.
- The plugin is gentler on fanedit.org: one request at a time, a second apart by default, with pages cached for 30 minutes.
- The overview keeps its line breaks in Jellyfin's web client.
- The plugin has an image in Jellyfin's catalog and plugin pages.

### Removed
- The ImageSharp library. Images are no longer downloaded twice just to measure them.

### Fixed
- **Updated for fanedit.org's current site** ([#2](https://github.com/raetha/Jellyfin.Plugin.IFDB/issues/2)). fanedit.org's pages had changed and the plugin could no longer read them, so searches and scans found nothing. It now reads the current layout, handles searches that jump straight to a single match, and identifies itself to the site (requests without one are often refused).
- Unidentified fanedits are now matched automatically during library scans. Before, they only got metadata through **Identify**.
- Trusted Reviewer ratings showed as a tiny critic score (9.4 out of 10 appeared as 9%). They now show as 94%.
- A rating with no reviews behind it is no longer shown as 0.

### Security
- Images are only downloaded from public web addresses, must really be JPEG, PNG, GIF or WebP files (checked by their content), and are limited to 20 MB. Anything else, such as an SVG or a web page posing as an image, is skipped.
- Text taken from fanedit.org is cleaned of control characters, hidden text-direction characters and HTML before it's saved. Pages are limited to 5 MB.

### Internal
- Over 200 automated tests covering every line of the plugin, run on every change.
- Automated releases: each release is built, tested and published from this changelog. Development builds are published from every change to the `dev` branch.
- Weekly checks against the newest Jellyfin release and the live fanedit.org site.

## [1.11.0] - 2026-10-30

The last version for Jellyfin 10.11, with the same fixes and features as 2.0.0 above. Jellyfin 12 servers are offered 2.0.0 instead.

## [1.10.11] - 2025-11-17

- First release, for Jellyfin 10.11: searches fanedit.org by title and fetches the faneditor, genres, rating, year, summary and poster.

[Unreleased]: https://github.com/raetha/Jellyfin.Plugin.IFDB/compare/2.1.0...dev
[2.1.0]: https://github.com/raetha/Jellyfin.Plugin.IFDB/compare/2.0.1...2.1.0
[2.0.1]: https://github.com/raetha/Jellyfin.Plugin.IFDB/compare/v2.0.0...2.0.1
[1.11.1]: https://github.com/raetha/Jellyfin.Plugin.IFDB/compare/v1.11.0...1.11.1
[2.0.0]: https://github.com/raetha/Jellyfin.Plugin.IFDB/compare/v1.10.11.0...v2.0.0
[1.11.0]: https://github.com/raetha/Jellyfin.Plugin.IFDB/compare/v1.10.11.0...v1.11.0
[1.10.11]: https://github.com/raetha/Jellyfin.Plugin.IFDB/releases/tag/v1.10.11.0
