"use strict";

// The rules every workflow here follows (docs/development.md, "Branches and workflows").

const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("fs");
const path = require("path");
const YAML = require("yaml");

const root = path.join(__dirname, "..");
const directory = path.join(root, ".github", "workflows");
const workflows = fs.readdirSync(directory).map(file => ({
  file,
  content: YAML.parse(fs.readFileSync(path.join(directory, file), "utf8")),
}));
const jobs = workflows.flatMap(({ file, content }) =>
  Object.entries(content.jobs).map(([id, job]) => ({ name: `${file} ${id}`, steps: [], ...job })));

test("workflows are read-only unless a job says otherwise", () => {
  for (const { file, content } of workflows) {
    assert.deepEqual(content.permissions, { contents: "read" }, file);
  }
});

test("actions are pinned to full commit ids", () => {
  for (const job of jobs) {
    for (const uses of [job.uses, ...job.steps.map(step => step.uses)].filter(Boolean)) {
      assert.match(uses, /^\.\/|@([0-9a-f]{40}|[0-9a-f]{64})$/, `${job.name}: ${uses}`);
    }
  }
});

test("scripts get values through the environment, never pasted in", () => {
  for (const job of jobs) {
    for (const step of job.steps) {
      assert.ok(!(step.run || "").includes("${{"), `${job.name}: ${step.name}`);
    }
  }
});

test("only jobs that push with git keep the token on disk", () => {
  for (const job of jobs) {
    const pushes = job.steps.some(step => /git push/.test(step.run || ""));
    for (const step of job.steps.filter(s => (s.uses || "").startsWith("actions/checkout@"))) {
      assert.equal(step.with["persist-credentials"], pushes ? undefined : false, job.name);
    }
  }
});

test("CI passed waits for every other CI job", () => {
  const { ci, ...checks } = workflows.find(w => w.file === "ci.yaml").content.jobs;
  assert.deepEqual([...ci.needs].sort(), Object.keys(checks).sort());
});

// A plugin only loads on a server at least as new as the packages it was built with, so building
// with anything newer than targetAbi offers it to servers that can't run it.
test("the plugin is built with the oldest Jellyfin it's offered to", () => {
  const { targetAbi } = YAML.parse(fs.readFileSync(path.join(root, "build.yaml"), "utf8"));
  const project = fs.readFileSync(path.join(root, "Jellyfin.Plugin.Ifdb", "Jellyfin.Plugin.Ifdb.csproj"), "utf8");
  const packages = /<JellyfinPackageVersion [^>]*>([^<]*)</.exec(project)[1];
  assert.equal(`${packages}.0`, targetAbi);

  // Jellyfin's images are tagged 12.0, 12.1 and so on, and 12 for the newest 12.
  const [major, minor] = targetAbi.split(".");
  const { server } = workflows.find(w => w.file === "ci.yaml").content.jobs;
  assert.deepEqual(server.strategy.matrix.jellyfin, [`${major}.${minor}`, major]);
});
