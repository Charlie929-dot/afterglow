import { spawn, spawnSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { createHash } from "node:crypto";
import { join, resolve } from "node:path";
import { homedir } from "node:os";
import assert from "node:assert/strict";

process.chdir(import.meta.dirname);
const run = (...args) => {
  const result = spawnSync(process.execPath, args, { stdio: "inherit" });
  if (result.error) throw result.error;
  return result.status === 0;
};
if (process.argv.includes("--setup")) {
  // npm 11 exports the user allow-list as a CLI-only option to nested npm.
  delete process.env.npm_config_allow_scripts;
  if (!run(process.env.npm_execpath, "ci", "--ignore-scripts", "--include=dev", "--no-audit", "--no-fund") ||
      !run(process.env.npm_execpath, "run", "build")) process.exit(1);
  process.env.PLAYWRIGHT_SKIP_BROWSER_GC = "1";
  const install = () => run("node_modules/playwright-core/cli.js", "install", "chromium", "--no-shell");
  if (!install()) {
    if (!(process.env.PLAYWRIGHT_CHROMIUM_DOWNLOAD_HOST || process.env.PLAYWRIGHT_DOWNLOAD_HOST)) process.exit(1);
    console.warn("Retrying via Playwright's default CDN");
    delete process.env.PLAYWRIGHT_CHROMIUM_DOWNLOAD_HOST;
    delete process.env.PLAYWRIGHT_DOWNLOAD_HOST;
    if (!install()) process.exit(1);
  }
}
const { chromium } = await import("playwright-core");
const dir = resolve("dist");
const { key } = JSON.parse(readFileSync(join(dir, "manifest.json")));
const id = createHash("sha256").update(Buffer.from(key,"base64")).digest("hex")
  .slice(0,32).replace(/./g, x => String.fromCharCode(97 + parseInt(x,16)));
const home = "chrome-extension://" + id + "/index.html";
const flags = ["--disable-extensions-except=" + dir, "--load-extension=" + dir];
const binary = chromium.executablePath();
if (!existsSync(binary)) throw Error("Run npm run deploy to install Chrome for Testing");
if (process.argv.includes("--check") || process.argv.includes("--setup")) {
  const ctx = await chromium.launchPersistentContext("", {
    executablePath: binary, headless: true, args: flags, chromiumSandbox: true
  });
  try {
    ctx.setDefaultTimeout(10000);
    const sw = ctx.serviceWorkers()[0] || await ctx.waitForEvent("serviceworker");
    assert.equal(sw.url(), home.replace("index.html", "worker.js"));
    const p = ctx.pages().find(tab => tab.url() === home) ||
      await ctx.waitForEvent("page", { predicate: tab => tab.url() === home });
    assert.equal(await p.locator(".time").innerText().then(s=>s.replace(/\s/g,"")), "25:00");
    const toggle = () => p.click('[data-act="toggle"]');
    const rules = async active => p.waitForFunction(async state =>
      !!(await chrome.declarativeNetRequest.getDynamicRules()).length === state, active);
    await toggle();
    await rules(true);
    const tab = await ctx.newPage();
    const link = "https://www.reddit.com/afterglow?check=1";
    await tab.goto(link);
    assert.equal(await tab.inputValue("#url"), link);
    await tab.fill("#note", "Read later");
    await tab.click("button.accent");
    await p.waitForSelector('[data-act="later"] b');
    await toggle();
    await rules(false);
    await p.reload();
    await p.click('[data-act="later"]');
    assert.match(await p.innerText("dialog"), /Read later/);
    console.log("PASS", ctx.browser().version(), "focus, redirect, capture, pause, persistence");
  } finally {
    await ctx.close();
  }
}
if (!process.argv.includes("--check")) {
  if (process.platform === "win32" && process.argv.includes("--setup")) {
    const shortcut = spawnSync("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command", `
      $ErrorActionPreference = "Stop"
      $path = Join-Path ([Environment]::GetFolderPath("Desktop")) "Afterglow.lnk"
      $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
      if ((Test-Path -LiteralPath $path) -and $shortcut.Description -ne "Afterglow focus browser") {
        throw "Existing desktop shortcut left unchanged."
      }
      $shortcut.Description = "Afterglow focus browser"
      $shortcut.TargetPath = $env:AFTERGLOW_NODE
      $shortcut.WorkingDirectory = (Get-Location).Path
      $shortcut.Arguments = "launch.mjs"
      $shortcut.WindowStyle = 7
      $shortcut.Save()
    `], { env: { ...process.env, AFTERGLOW_NODE: process.execPath }, stdio: "inherit", windowsHide: true });
    if (shortcut.status !== 0) console.warn("Shortcut unavailable. Use npm start.");
  }
  const profile = process.platform === "win32"
    ? join(process.env.LOCALAPPDATA, "Afterglow", "Profile")
    : join(homedir(), ".afterglow", "profile");
  const child = spawn(binary, [...flags, "--no-first-run", "--no-default-browser-check",
    "--user-data-dir=" + profile, "chrome://newtab/"], { stdio: "ignore", detached: true });
  child.once("spawn", () => console.log("Opening Afterglow", home));
  child.unref();
}
