#!/usr/bin/env node
// Runs the packaged plugin in a real Jellyfin server and lets it identify a movie.
//
//   node server-check.js <Jellyfin image tag> <folder with the unpacked plugin>
//
// Needs Docker. Jellyfin refuses a plugin built for a newer server and only says so in its log,
// which no unit test shows. fanedit.org is replaced by the test pages, served from here.

"use strict";

const assert = require("node:assert/strict");
const { execFileSync } = require("node:child_process");
const fs = require("fs");
const http = require("http");
const os = require("os");
const path = require("path");

const pluginId = "0f18c602-5d24-4f88-bb6e-9e59a2efb1cd";
const fixtures = path.join(__dirname, "..", "Jellyfin.Plugin.Ifdb.Tests", "Fixtures");
const image = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==", "base64");
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
const docker = (...args) => execFileSync("docker", args, { encoding: "utf8", stdio: ["ignore", "pipe", "pipe"] }).trim();

// The plugin only downloads images from public-looking names, so the container maps one to this machine.
function startSite() {
  let address;
  const server = http.createServer((request, response) => {
    const { pathname } = new URL(request.url, "http://site");
    const page = pathname.startsWith("/fanedit-search/") ? "search.html" : pathname === "/m4s-the-hobbit-book-edit/" ? "entry.html" : null;
    if (/\.(jpe?g|png|webp)$/i.test(pathname)) {
      response.writeHead(200, { "Content-Type": "image/png" }).end(image);
    } else if (page) {
      const html = fs.readFileSync(path.join(fixtures, page), "utf8")
        .replace(/https?:\/\/[a-z0-9.-]*(fanedit\.org|digitaloceanspaces\.com)/g, address);
      response.writeHead(200, { "Content-Type": "text/html; charset=utf-8" }).end(html);
    } else {
      response.writeHead(404).end();
    }
  });
  return new Promise(resolve => server.listen(0, "0.0.0.0", () => {
    address = `http://ifdb.example.com:${server.address().port}`;
    resolve({ server, address });
  }));
}

function connect(port) {
  let token = "";
  const call = async (method, url, body) => {
    const response = await fetch(`http://127.0.0.1:${port}${url}`, {
      method,
      headers: {
        Authorization: `MediaBrowser Client="check", Device="check", DeviceId="check", Version="1"${token && `, Token="${token}"`}`,
        "Content-Type": "application/json",
      },
      body: body && JSON.stringify(body),
    });
    const text = await response.text();
    if (!response.ok) {
      throw new Error(`${method} ${url}: HTTP ${response.status} ${text.slice(0, 200)}`);
    }
    return /json/.test(response.headers.get("content-type") || "") ? JSON.parse(text) : text;
  };
  return { call, signIn: value => { token = value; } };
}

async function until(what, seconds, attempt) {
  let last;
  for (const end = Date.now() + seconds * 1000; Date.now() < end; await sleep(1000)) {
    try {
      const result = await attempt();
      if (result) {
        return result;
      }
    } catch (error) {
      last = error;
    }
  }
  throw new Error(`${what} didn't happen within ${seconds} seconds${last ? `: ${last.message}` : ""}`);
}

async function check({ call, signIn }, site) {
  // The first user exists only once the server has finished starting.
  await until("Jellyfin's start", 120, () => call("GET", "/Startup/User"));
  await call("POST", "/Startup/User", { Name: "check", Password: "check" });
  await call("POST", "/Startup/Complete");
  const { AccessToken, User } = await call("POST", "/Users/AuthenticateByName", { Username: "check", Pw: "check" });
  signIn(AccessToken);

  const { Version } = await call("GET", "/System/Info/Public");
  const plugin = (await call("GET", "/Plugins")).find(p => p.Id.replaceAll("-", "") === pluginId.replaceAll("-", ""));
  assert.equal(plugin?.Status, "Active", `Jellyfin ${Version} didn't load the plugin`);
  console.log(`Jellyfin ${Version} loaded ${plugin.Name} ${plugin.Version}`);

  assert.match(await call("GET", "/web/ConfigurationPage?name=IFDB"), /id="IfdbConfigForm"/);
  const settings = await call("GET", `/Plugins/${pluginId}/Configuration`);
  await call("POST", `/Plugins/${pluginId}/Configuration`, { ...settings, BaseUrl: site.address, RequestDelayMilliseconds: 0 });

  const only = { MetadataFetchers: ["IFDB"], MetadataFetcherOrder: ["IFDB"], ImageFetchers: ["IFDB"], ImageFetcherOrder: ["IFDB"] };
  await call("POST", "/Library/VirtualFolders?name=Fanedits&collectionType=movies&refreshLibrary=false", {
    LibraryOptions: { PathInfos: [{ Path: "/media" }], TypeOptions: [{ Type: "Movie", ...only }] },
  });
  const query = `/Items?userId=${User.Id}&recursive=true&includeItemTypes=Movie&fields=ProviderIds,Tags,Overview,People`;
  // A new server scans its libraries by itself soon after it starts, and ignores a request for a scan
  // while one is running, even if that one began before the library was there. So ask whenever it's idle.
  const scan = async () => {
    const task = (await call("GET", "/ScheduledTasks")).find(t => t.Key === "RefreshLibrary");
    if (task.State === "Idle") {
      await call("POST", `/ScheduledTasks/Running/${task.Id}`);
    }
  };
  // Jellyfin saves a movie in steps, so any of these can still be missing when the movie is listed.
  const movie = await until("Identifying the movie", 60, async () => {
    const [item] = (await call("GET", query)).Items;
    if (!item) {
      await scan();
    }
    assert.equal(item?.ProviderIds.IFDB, "m4s-the-hobbit-book-edit");
    assert.equal(item.Name, "M4\u2019s The Hobbit Book Edit");
    assert.ok(item.Overview?.includes("Intention:") && item.Tags.includes("Shortcut") && item.People.some(p => p.Name === "M4"), "Details are missing");
    assert.ok(item.ImageTags.Primary, "The poster is missing");
    return item;
  });
  console.log(`It identified "${movie.Name}", with its details and poster`);
}

async function main([tag, plugin]) {
  if (!tag || !plugin) {
    throw new Error("Usage: server-check.js <Jellyfin image tag> <folder with the unpacked plugin>");
  }

  const movie = "M4's The Hobbit Book Edit (2015)";
  const work = fs.mkdtempSync(path.join(os.tmpdir(), "ifdb-check-"));
  fs.cpSync(plugin, path.join(work, "plugin"), { recursive: true });
  fs.mkdirSync(path.join(work, "media", movie), { recursive: true });
  fs.writeFileSync(path.join(work, "media", movie, `${movie}.mp4`), "not a real video; only its name matters");

  const site = await startSite();
  let container;
  try {
    container = docker("run", "--detach", "--publish", "127.0.0.1::8096", "--add-host", "ifdb.example.com:host-gateway",
      "--volume", `${path.join(work, "plugin")}:/config/plugins/IFDB`, "--volume", `${path.join(work, "media")}:/media:ro`, `jellyfin/jellyfin:${tag}`);
    await check(connect(docker("port", container, "8096/tcp").split("\n")[0].split(":").pop()), site);
  } catch (error) {
    if (container) {
      const log = execFileSync("sh", ["-c", "docker logs \"$0\" 2>&1", container], { encoding: "utf8" });
      console.error(log.split("\n").filter(line => /ifdb|\[ERR\]|\[FTL\]/i.test(line)).join("\n"));
    }
    throw error;
  } finally {
    if (container) {
      docker("rm", "--force", "--volumes", container);
    }
    site.server.close();
    site.server.closeAllConnections();
  }
}

main(process.argv.slice(2)).catch(error => {
  console.error(error.message);
  process.exitCode = 1;
});
