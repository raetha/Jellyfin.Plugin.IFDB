# Getting through fanedit.org's Cloudflare check

fanedit.org is behind Cloudflare's bot protection, which can answer the plugin with a check that only a browser passes. **The plugin does nothing to get past it:** it stops asking for 15 minutes (`IfdbClient.BlockedPause`) and says so in the log. This page records what could be done instead, so it doesn't have to be worked out again. Nothing here is planned; building any of it is the owner's decision (left out on 2027-01-01, when the plugin worked for the owner and the site's admins hadn't answered).

## 1. fanedit.org lets the plugin through

The only real fix, and it needs no code: the plugin already names itself in every request (`Jellyfin-IFDB/<version> (+<project page>)`). What the site's admins would do depends on which Cloudflare feature is stopping it:

| Feature | What lets the plugin through |
|---|---|
| A WAF rule, or Super Bot Fight Mode | A custom rule with the **Skip** action for User-Agents starting with `Jellyfin-IFDB/`, ideally only for searches and fanedit pages |
| Bot Fight Mode | It can't be skipped by a rule, only turned off or replaced with one of the above ([Cloudflare's guide](https://developers.cloudflare.com/bots/troubleshooting/false-positives/)) |

Anyone can claim a User-Agent, so the admins may prefer a rate limit beside the rule, or a key the plugin sends in a header. A key in a public plugin isn't secret either, so it would have to be one per user, in a setting.

## 2. Cookies from the user's own browser

Passing the check in a browser sets a `cf_clearance` cookie. The plugin could have a setting for that cookie and send it with the User-Agent of the browser it came from (that setting exists already).

- **Work:** small. One setting, one header in `IfdbClient.CreateRequest`, sent only to the configured site, and never logged.
- **Catches:** Cloudflare [ties the cookie to the visitor and device](https://developers.cloudflare.com/cloudflare-challenges/concepts/clearance/) it was given to, so it may be refused from a Jellyfin server, above all one on another connection. It expires after a time the site chooses, and then somebody has to copy a new one. It's no use for unattended scans.

## 3. A challenge solver the user runs

[circulon/fanedit-provider](https://github.com/circulon/fanedit-provider) (for Plex) does this: a separate service, [FlareSolverr](https://github.com/FlareSolverr/FlareSolverr) or Byparr, opens the page in a real browser and returns the page, the cookies and the browser's User-Agent.

How it would fit here:

1. A "Challenge solver address" setting, empty by default, which leaves the plugin as it is now.
2. In `IfdbClient.FetchAsync`, where a challenge is recognised: with an address set, post `{"cmd": "request.get", "url": ..., "maxTimeout": ...}` to the solver's `/v1` before pausing.
3. Read the page from `solution.response`, and keep `solution.cookies` and `solution.userAgent` in `IfdbRequestState` for the next requests, which must send both together. Use the solver again only when one is challenged.
4. If the solver fails, or its cookies are refused, pause as now. fanedit-provider doesn't try another solve for 5 minutes.
5. Keep one request at a time, the delay and the cache: a solver is no reason to ask for more.

- **Work:** the largest. A second HTTP protocol with its own timeouts (a solve can take a minute, in a queue that's one request wide), a settings section, tests, and a support burden for a service the project doesn't control.
- **Catches:** users have to run a browser in a container, with the memory that takes, on the same connection as Jellyfin. Solvers break whenever Cloudflare changes its check, and cookies are sometimes refused when they're reused outside the solver's browser. The solver's address is on the local network, so it must be a setting only, never an address taken from a page.
- **The site's wishes:** this gets around protection that the admins switched on. Ask them again first, and don't make it the default.

## If it's ever needed

Ask fanedit.org again first. If there's still no answer and the plugin is blocked for most users, option 3 as an optional setting is the one that works for library scans. Option 2 costs little but helps few.
