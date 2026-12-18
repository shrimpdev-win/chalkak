// Node.js and an installed Chromium browser only. The DevTools transport uses inherited
// pipes, so even the test never serves the installer over HTTP or opens a debug port.
"use strict";
const assert = require("node:assert/strict");
const { spawn } = require("node:child_process");
const { randomBytes } = require("node:crypto");
const fs = require("node:fs");
const path = require("node:path");
const os = require("node:os");
const { pathToFileURL } = require("node:url");

const root = path.resolve(__dirname, "../..");
const output = path.join(root, "시안", "modern-installer-qa");
const read = file => fs.readFileSync(path.join(root, file), "utf8");
const asset = name => read("installer/src/" + name);
const translations = JSON.parse(asset("translations.json"));
const langs = ["en", "ko", "zh", "ja"];
const version = read("installer/Cargo.toml").match(/^version = "(.*?)"/m)[1];
const license = read("LICENSE");
const html = asset("wizard.html")
  .replaceAll("__NONCE__", randomBytes(16).toString("hex"))
  .replace("__STYLE__", () => asset("wizard.css"))
  .replace("__SCRIPT__", () => asset("wizard.js"));
const quick = process.argv.includes("--quick");

assert.deepEqual(Object.keys(translations), langs);
for (const code of langs) {
  assert.deepEqual(Object.keys(translations[code]), Object.keys(translations.en));
  for (const [key, value] of Object.entries(translations[code])) {
    assert.ok(value.trim(), code + " missing " + key);
    assert.deepEqual(value.match(/\{\d+\}/g), translations.en[key].match(/\{\d+\}/g));
  }
}
assert.match(html, /default-src 'none'/);
assert.doesNotMatch(html, /unsafe-inline|unsafe-eval|__NONCE__|__STYLE__|__SCRIPT__/);

function browserPath() {
  const locations = [process.env.ProgramFiles, process.env["ProgramFiles(x86)"], process.env.LOCALAPPDATA].filter(Boolean);
  const apps = ["Google/Chrome/Application/chrome.exe", "Microsoft/Edge/Application/msedge.exe"];
  const browser = locations.flatMap(loc => apps.map(app => path.join(loc, app))).find(fs.existsSync);
  assert(browser, "Install Edge or Chrome to run the offline visual checks.");
  return browser;
}

function startBrowser(userDir) {
  const child = spawn(browserPath(), [
    "--headless=new", "--remote-debugging-pipe", "--no-first-run", "--no-default-browser-check",
    "--disable-background-networking", "--disable-extensions", "--disable-sync", "--disable-component-update",
    "--disable-default-apps", "--disable-features=Translate", "--disable-gpu", "--hide-scrollbars",
    "--user-data-dir=" + userDir, "about:blank"
  ], { windowsHide: true, stdio: ["ignore", "ignore", "pipe", "pipe", "pipe"] });
  let counter = 0, pending = Buffer.alloc(0), stderr = "";
  const waiting = new Map(), errors = [];
  const exited = new Promise(resolve => child.once("exit", resolve));
  child.stderr.on("data", data => { stderr = (stderr + data).slice(-1500); });
  const fail = e => {
    for (const { reject } of waiting.values()) reject(e);
    waiting.clear();
  };
  child.on("error", fail);
  child.once("exit", code => fail(new Error("Browser exited " + code + " " + stderr)));
  child.stdio[3].on("error", fail);
  child.stdio[4].on("error", fail);
  child.stdio[4].on("data", data => {
    pending = Buffer.concat([pending, data]);
    let split;
    while ((split = pending.indexOf(0)) !== -1) {
      const message = JSON.parse(pending.subarray(0, split).toString("utf8"));
      pending = pending.subarray(split + 1);
      if (message.method === "Runtime.exceptionThrown") {
        const exception = message.params.exceptionDetails;
        errors.push(exception.exception?.description || exception.text);
      } else if (message.method === "Log.entryAdded" && message.params.entry.level === "error") {
        errors.push(message.params.entry.text);
      }
      const call = waiting.get(message.id);
      if (!call) continue;
      waiting.delete(message.id);
      if (message.error) call.reject(new Error(message.error.message));
      else call.resolve(message.result);
    }
  });
  const send = (method, params = {}, sessionId) => new Promise((resolve, reject) => {
    const id = ++counter;
    const timer = setTimeout(() => {
      waiting.delete(id);
      reject(new Error(method + " timed out. " + stderr));
    }, 20000);
    waiting.set(id, {
      resolve(value) { clearTimeout(timer); resolve(value); },
      reject(error) { clearTimeout(timer); reject(error); }
    });
    child.stdio[3].write(JSON.stringify({ id, sessionId, method, params }) + "\0");
  });
  return { send, errors, async close() {
    if (child.exitCode === null) {
      await send("Browser.close").catch(() => {});
      const timer = setTimeout(() => child.kill(), 5000);
      await exited;
      clearTimeout(timer);
    }
  } };
}

async function connect(browser) {
  const { targetId } = await browser.send("Target.createTarget", { url: "about:blank" });
  const { sessionId } = await browser.send("Target.attachToTarget", { targetId, flatten: true });
  const cdp = (method, params) => browser.send(method, params, sessionId);
  await cdp("Page.enable");
  await cdp("Runtime.enable");
  await cdp("Log.enable");
  const evaluate = async (fn, ...args) => {
    const expression = "(" + fn.toString() + ")(..." + JSON.stringify(args) + ")";
    const result = await cdp("Runtime.evaluate", { expression, returnByValue: true, awaitPromise: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const metrics = (height, scale, dark, reduce = true) => Promise.all([
    cdp("Emulation.setDeviceMetricsOverride", { width: 392, height, deviceScaleFactor: scale, mobile: false }),
    cdp("Emulation.setEmulatedMedia", { features: [
      { name: "prefers-color-scheme", value: dark ? "dark" : "light" },
      { name: "prefers-reduced-motion", value: reduce ? "reduce" : "no-preference" }
    ] })
  ]);
  const init = async (lang, dark, mode = "new") => {
    const installed = { new: "", update: "1.2.0", reinstall: version, downgrade: "1.4.0" }[mode];
    const info = { lang, mode, installed, desktop: mode !== "new", autostart: mode === "reinstall" };
    const messages = await evaluate((markup, data) => {
      document.open();
      window.messages = [];
      window.ipc = { postMessage: raw => window.messages.push(JSON.parse(raw)) };
      document.write(markup);
      document.close();
      window.setupUpdate(data);
      return window.messages;
    }, html, { event: "init", info, dark, translations, version, license });
    assert.deepEqual(messages.map(item => item.action), ["ready", "mounted"]);
  };
  const update = data => evaluate(event => window.setupUpdate(event), data);
  const click = id => evaluate(name => document.getElementById(name).click(), id);
  const focus = id => evaluate(name => document.getElementById(name).focus(), id);
  const key = async (key, code, vk, modifiers = 0) => {
    const info = { key, code, modifiers, windowsVirtualKeyCode: vk, nativeVirtualKeyCode: vk };
    const text = key === "Enter" ? "\r" : key === " " ? " " : "";
    await cdp("Input.dispatchKeyEvent", { ...info, text, type: "keyDown" });
    await cdp("Input.dispatchKeyEvent", { ...info, type: "keyUp" });
  };
  return { cdp, evaluate, metrics, init, update, click, focus, key };
}

// Evaluated inside the browser. Use the actual rendered text ranges and composited
// ancestor colors. The offline license is the only intentionally scrollable area.
function audit() {
  const errors = [];
  const visible = el => el.getClientRects().length && getComputedStyle(el).visibility !== "hidden";
  const name = el => el.id || el.tagName + " in " + (el.parentElement?.id || el.parentElement?.tagName);
  const contains = (box, r) => r.left >= box.left - 1 && r.top >= box.top - 1 &&
    r.right <= box.right + 1 && r.bottom <= box.bottom + 1;
  const overlap = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > 1 &&
    Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > 1;
  const view = { left: 0, top: 0, right: innerWidth, bottom: innerHeight };
  const rgb = color => color.match(/[\d.]+/g).map(Number);
  const lum = color => color.slice(0, 3).map(value => {
    const c = value / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  }).reduce((total, value, i) => total + [0.2126, 0.7152, 0.0722][i] * value, 0);
  const blend = (top, bottom) => {
    const alpha = top[3] ?? 1;
    return bottom.map((value, i) => top[i] * alpha + value * (1 - alpha));
  };
  const background = element => {
    const stack = [];
    for (let current = element; current; current = current.parentElement) {
      stack.unshift(rgb(getComputedStyle(current).backgroundColor));
    }
    return stack.reduce((color, layer) => blend(layer, color), [255, 255, 255]);
  };
  let min = 21, texts = 0;
  const rectangles = [];
  for (const el of document.querySelectorAll("body, body *")) {
    if (!visible(el) || el instanceof SVGElement) continue;
    const rect = el.getBoundingClientRect();
    const style = getComputedStyle(el);
    const scrollText = el.matches("#terms span");
    if (!scrollText && !contains(view, rect)) errors.push("outside window " + name(el));
    if (el.clientWidth && el.scrollWidth > el.clientWidth + 1) errors.push("horizontal overflow " + name(el));
    if (el.id !== "terms" && el.clientHeight && el.scrollHeight > el.clientHeight + 1) errors.push("vertical overflow " + name(el));
    if (el.tagName === "BUTTON" && !el.innerText.trim() && !el.getAttribute("aria-label")) errors.push("unnamed button " + name(el));
    for (const node of el.childNodes) {
      if (node.nodeType !== Node.TEXT_NODE || !node.textContent.trim()) continue;
      const bg = background(el), fg = blend(rgb(style.color), bg);
      const a = lum(fg), b = lum(bg);
      const ratio = (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
      if (ratio < 4.5) errors.push("contrast " + name(el) + " " + ratio.toFixed(3));
      min = Math.min(min, ratio);
      texts++;
      const range = document.createRange();
      range.selectNodeContents(node);
      for (const r of range.getClientRects()) {
        if (r.width < 1) continue;
        if (!contains(rect, r) || (!scrollText && !contains(view, r))) errors.push("clipped text " + name(el) + " " + el.innerText);
        if (scrollText) {
          const bounds = document.getElementById("terms").getBoundingClientRect();
          if (r.left < bounds.left || r.right > bounds.right) errors.push("license line does not wrap");
          continue;
        }
        for (let p = el.parentElement; p; p = p.parentElement) {
          if (getComputedStyle(p).overflow !== "visible" && !contains(p.getBoundingClientRect(), r)) {
            errors.push("clipped by " + name(p) + " " + name(el));
          }
        }
        rectangles.push({ r, label: name(el) });
      }
    }
  }
  function checkPairs(items) {
    items.forEach(({ r, label }, i) => {
      for (const other of items.slice(i + 1)) if (overlap(r, other.r)) errors.push("overlap " + label + " / " + other.label);
    });
  }
  checkPairs(rectangles);
  for (const selector of [
    "button, #steps, #destination, #terms", "#hero, #start, #message, #actions, #meta",
    "#headline, #subtitle, #choices", "#notice, #progress", "#brand, #version",
    "#label, #title, #description", "#license h1, #terms, #back", "#phases li",
    "#autostart > *", "#desktop > *", "#primary > *", "#destination > *"
  ]) {
    checkPairs([...document.querySelectorAll(selector)].filter(visible)
      .map(el => ({ r: el.getBoundingClientRect(), label: name(el) })));
  }
  if (document.body.dataset.state !== "license" && document.querySelector("#hero svg").getBoundingClientRect().height < 72)
    errors.push("hero collapsed");
  if (document.body.innerText.includes("undefined") || !texts) errors.push("missing translated text");
  if (matchMedia("(prefers-reduced-motion: reduce)").matches &&
      document.getAnimations().some(animation => animation.playState === "running")) errors.push("motion not disabled");
  return { errors: [...new Set(errors)], min, texts };
}

const scenes = [
  ["new", "new"], ["update", "update"], ["reinstall", "reinstall"], ["downgrade", "downgrade"],
  ["license", "new", "license"],
  ...["verify", "install", "options"].map(stage => [stage, "new", { event: "progress", stage }]),
  ["done", "new", { event: "done" }], ["updated", "update", { event: "done" }],
  ["reinstalled", "reinstall", { event: "done" }],
  ...[
    ["integrity", "none"], ["temp", "install"], ["close_app", "install"], ["conflict", "install"],
    ["options_error", "options"], ["launch_error", "launch"], ["busy", "install"],
    ["unknown", "install"], ["newer", "none"]
  ].map(([reason, retry]) => ["error-" + reason.replace("_error", "").replace("_", "-"), "new", { event: "error", reason, retry }])
];

async function runVisuals(page, errors) {
  let checks = 0, images = 0, minimum = 21;
  const issues = [];
  const check = async name => {
    const result = await page.evaluate(audit);
    minimum = Math.min(minimum, result.min);
    if (result.errors.length) issues.push(name + " " + result.errors.join(" | "));
    checks++;
  };
  const codes = quick ? ["ko"] : langs;
  for (const lang of codes) {
    for (const theme of ["light", "dark"]) {
      const dark = theme === "dark";
      for (const [height, scale] of (quick ? [[488, 2]] : [[488, 2], [438, 1.25]])) {
        await page.metrics(height, scale, dark);
        for (const [scene, mode, change] of scenes) {
          if (quick && !["new", "license", "install", "updated", "error-options", "downgrade"].includes(scene)) continue;
          const name = [lang, theme, scene].join("-");
          await page.init(lang, dark, mode);
          if (change === "license") await page.click("licenseLink");
          else if (change) await page.update(change);
          await check(name + " " + height);
          if (height === 488) {
            const { data } = await page.cdp("Page.captureScreenshot", { format: "png", captureBeyondViewport: false });
            const buffer = Buffer.from(data, "base64");
            assert.deepEqual([buffer.readUInt32BE(16), buffer.readUInt32BE(20)], [784, 976]);
            fs.writeFileSync(path.join(output, name + ".png"), buffer);
            images++;
          }
        }
      }
      for (const scale of [1, 1.25, 1.5, 2]) {
        await page.metrics(455, scale, dark);
        await page.init(lang, dark, "update");
        await check(lang + "-" + theme + "-" + scale);
      }
      await exercise(page, lang, dark, check);
    }
  }
  issues.push(...errors);
  assert.equal(issues.length, 0, issues.slice(0, 20).join("\n"));
  assert.equal(images, (quick ? 12 : scenes.length * 8));
  if (!quick) {
    const index = path.join(output, "index.html");
    const gallery = read("installer/tests/gallery.html").replaceAll("__VERSION__", version)
      .replace("__SCENES__", JSON.stringify(scenes.map(row => row[0])))
      .replace("__CHECKS__", checks).replace("__CONTRAST__", minimum.toFixed(3));
    fs.writeFileSync(index, gallery);
    await page.cdp("Emulation.setDeviceMetricsOverride", { width: 1024, height: 900, deviceScaleFactor: 1, mobile: false });
    const navigation = await page.cdp("Page.navigate", { url: pathToFileURL(index).href });
    assert(!navigation.errorText, navigation.errorText);
    const summary = await page.evaluate(async () => {
      if (document.readyState !== "complete") await new Promise(resolve => addEventListener("load", resolve, { once: true }));
      const pick = async selector => {
        const ready = new Promise(resolve => addEventListener("hashchange", resolve, { once: true }));
        document.querySelector(selector).click();
        await ready;
        await Promise.all([...document.images].map(image => image.decode()));
      };
      await pick('[data-code="ja"]');
      await pick("#next");
      return [location.hash, document.querySelector("select").length, ...[...document.images].map(image => image.naturalWidth)];
    });
    assert.deepEqual(summary, ["#ja/update", scenes.length, 784, 784]);
    assert.deepEqual(errors, []);
  }
  console.log("PASS " + images + " PNG | " + checks + " DOM audits | minimum contrast " +
    minimum.toFixed(3) + ":1 | 0 overflow, clipping, overlap or browser errors | keyboard, themes, IPC and reduced motion");
}

async function exercise(page, lang, dark, check) {
  const { evaluate, click, focus, key, update } = page;
  const sent = () => evaluate(() => window.messages.at(-1));
  const attr = (id, name) => evaluate((id, name) => document.getElementById(id).getAttribute(name), id, name);
  await page.init(lang, dark, "new");
  await key("Tab", "Tab", 9);
  assert(await evaluate(() => document.activeElement.matches("button:focus-visible") &&
    getComputedStyle(document.activeElement).outlineStyle === "solid"));
  await focus("autostart");
  await key(" ", "Space", 32);
  assert.equal(await attr("autostart", "aria-checked"), "true");
  await key("Tab", "Tab", 9);
  assert.equal(await evaluate(() => document.activeElement.id), "desktop");
  await key("Enter", "Enter", 13);
  assert.equal(await attr("desktop", "aria-checked"), "true");
  for (const code of langs) {
    assert.equal(await evaluate(language => {
      document.querySelector('#languages [lang="' + language + '"]').click();
      return document.documentElement.lang;
    }, code), code);
  }
  await evaluate(language => document.querySelector('#languages [lang="' + language + '"]').click(), lang);
  await update({ event: "theme", dark: !dark });
  assert.equal(await evaluate(() => document.documentElement.dataset.theme), dark ? "light" : "dark");
  await update({ event: "theme", dark });
  await check("toggles");
  for (const id of ["primary", "licenseLink", "desktop"]) {
    const center = await evaluate(target => {
      const r = document.getElementById(target).getBoundingClientRect();
      return { x: r.x + r.width / 2, y: r.y + r.height / 2 };
    }, id);
    await page.cdp("Input.dispatchMouseEvent", { type: "mouseMoved", ...center });
    assert(await evaluate(target => document.getElementById(target).matches(":hover"), id));
    await check("hover-" + id);
  }
  await page.cdp("Input.dispatchMouseEvent", { type: "mouseMoved", x: 0, y: 0 });
  await focus("licenseLink");
  await key("Enter", "Enter", 13);
  assert.equal(await evaluate(() => document.querySelector("#terms").textContent), license);
  assert(await evaluate(() => {
    const terms = document.querySelector("#terms");
    terms.scrollTop = terms.scrollHeight;
    return terms.scrollTop > 0 && terms.scrollHeight - terms.scrollTop <= terms.clientHeight + 1;
  }));
  await key("Escape", "Escape", 27);
  assert.equal(await evaluate(() => document.activeElement.id), "licenseLink");
  await click("primary");
  assert.deepEqual(await sent(), { action: "install", desktop: true, autostart: true });
  await click("close");
  await key("Escape", "Escape", 27);
  await evaluate(() => document.dispatchEvent(new KeyboardEvent("keydown", { key: "F4", altKey: true })));
  assert.equal((await sent()).action, "install");
  assert.equal(await attr("notice", "role"), "status");
  for (const [i, stage] of ["verify", "install", "options"].entries()) {
    await update({ event: "progress", stage });
    assert.equal(await attr("bar", "aria-valuenow"), String(i + 1));
    assert(await evaluate(() => document.querySelector("#close").disabled));
  }
  await update({ event: "error", reason: "options_error", retry: "options" });
  assert.equal(await attr("notice", "role"), "alert");
  await click("primary");
  assert.deepEqual(await sent(), { action: "retryOptions" });
  await update({ event: "done" });
  await click("primary");
  assert.deepEqual(await sent(), { action: "launch" });
  await update({ event: "error", reason: "launch_error", retry: "launch" });
  await click("primary");
  assert.deepEqual(await sent(), { action: "launch" });
  await page.init(lang, dark, "downgrade");
  await click("primary");
  assert.deepEqual(await sent(), { action: "close" });
  await page.init(lang, dark, "update");
  assert.equal(await attr("desktop", "aria-checked"), "true");
  assert.equal(await attr("autostart", "aria-checked"), "false");
  await key("Escape", "Escape", 27);
  assert.deepEqual(await sent(), { action: "close" });
}

async function main() {
  fs.mkdirSync(output, { recursive: true });
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), "chalkak-visual-"));
  const browser = startBrowser(profile);
  try {
    const page = await connect(browser);
    await runVisuals(page, browser.errors);
  } finally {
    await browser.close();
    fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 150 });
  }
}

main().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
