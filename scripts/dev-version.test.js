"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("fs");
const os = require("os");
const path = require("path");
const { execFileSync } = require("child_process");
const { latestRelease, devVersion } = require("./dev-version");

const tags = ["dev-build", "v1.10.11.0", "v1.11.0", "v2.0.0"];
const listing = version => [{ guid: "g", versions: [{ version }] }];

test("the latest release is the highest three-part tag, with or without a v", () => {
  assert.equal(latestRelease(tags), "2.0.0");
  assert.equal(latestRelease([...tags, "2.0.10", "2.0.9", ""]), "2.0.10");
  assert.equal(latestRelease(["dev-build"]), "0.0.0");
});

test("the number counts on from the last dev build", () => {
  assert.equal(devVersion(tags, listing("2.0.0.24")), "2.0.0.25");
});

test("the number restarts after a release", () => {
  assert.equal(devVersion([...tags, "2.1.0"], listing("2.1.0.0")), "2.1.0.1");
  assert.equal(devVersion([...tags, "2.1.0"], listing("2.0.0.24")), "2.1.0.1");
  assert.equal(devVersion(tags, []), "2.0.0.1");
});

test("a maintenance release doesn't change what dev builds are numbered from", () => {
  assert.equal(devVersion([...tags, "1.11.1"], listing("2.0.0.24")), "2.0.0.25");
});

test("command line reads tags from standard input", () => {
  const manifest = path.join(fs.mkdtempSync(path.join(os.tmpdir(), "dev-version-")), "manifest-dev.json");
  fs.writeFileSync(manifest, JSON.stringify(listing("2.0.0.24")));
  const printed = execFileSync(process.execPath, [path.join(__dirname, "dev-version.js"), manifest], { input: tags.join("\n") + "\n" });
  assert.equal(printed.toString(), "2.0.0.25\n");
});
