#!/usr/bin/env node
// Prints the next dev build's version: <latest release>.<n>, where n is one past the last dev build
// since that release, or 1 for the first.
//
//   git tag -l | node dev-version.js <manifest-dev.json>
//
// Jellyfin orders versions as four plain numbers and installs the highest from any repository. A
// dev build has to sort above the release before it and below the next one, so it's numbered from
// the latest release rather than from the upcoming version.
"use strict";

const fs = require("fs");
const { compareVersions } = require("./generate-manifest");

// Release tags have three parts ("2.1.0"; "v2.0.0" up to 2.0.0). The first release's "v1.10.11.0" isn't one.
function latestRelease(tags) {
  const releases = tags
    .map(tag => /^v?(\d+\.\d+\.\d+)$/.exec(tag.trim()))
    .filter(Boolean)
    .map(match => match[1])
    .sort(compareVersions);
  return releases.length > 0 ? releases[releases.length - 1] : "0.0.0";
}

// After a release, manifest-dev.json lists that release ("2.1.0.0"), so the next build is 2.1.0.1.
function devVersion(tags, manifest) {
  const base = latestRelease(tags);
  const builds = manifest
    .flatMap(plugin => plugin.versions)
    .map(entry => entry.version)
    .filter(version => version.startsWith(`${base}.`))
    .map(version => Number(version.slice(base.length + 1)));
  return `${base}.${Math.max(0, ...builds) + 1}`;
}

module.exports = { latestRelease, devVersion };

if (require.main === module) {
  const manifest = JSON.parse(fs.readFileSync(process.argv[2], "utf8"));
  console.log(devVersion(fs.readFileSync(0, "utf8").split("\n"), manifest));
}
