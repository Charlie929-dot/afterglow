const home = chrome.runtime.getURL("index.html");
chrome.action.onClicked.addListener(() => chrome.tabs.create({ url: home }));
async function sync() {
  const { until, sites, desktop } = await chrome.storage.local.get(["until", "sites", "desktop"]);
  const now = Date.now();
  const deadlines = [until, desktop?.until].filter(at => at > now);
  const domains = [...new Set([
    ...(until > now ? sites || [] : []),
    ...(desktop?.until > now ? desktop.sites : []),
  ])];
  const active = domains.length > 0;
  await chrome.declarativeNetRequest.updateDynamicRules({
    removeRuleIds: [1],
    addRules: active
      ? [
          {
            id: 1,
            priority: 1,
            condition: {
              requestDomains: domains,
              regexFilter: "^https?://.*",
              resourceTypes: ["main_frame"],
            },
            action: {
              type: "redirect",
              redirect: { regexSubstitution: home + "#later=\\0" },
            },
          },
        ]
      : [],
  });
  if (active) await chrome.alarms.create("end", { when: Math.min(...deadlines) });
  else await chrome.alarms.clear("end");
  await chrome.storage.local.set({ applied: domains, ruleError: false });
}
let pending = Promise.resolve();
function refresh() {
  pending = pending.then(sync, sync).catch(() => chrome.storage.local.set({ruleError:true}));
  return pending;
}
chrome.storage.onChanged.addListener(changes => {
  if (changes.until || changes.sites) refresh();
});
chrome.alarms.onAlarm.addListener(refresh);
chrome.runtime.onStartup.addListener(refresh);
chrome.runtime.onInstalled.addListener(refresh);

// Cold starts can navigate before the unpacked extension is registered.
async function openDashboard() {
  const tabs = await chrome.tabs.query({ url: home });
  if (!tabs.length) await chrome.tabs.create({ url: home });
}
chrome.runtime.onInstalled.addListener(({ reason }) => {
  if (reason === "install") openDashboard();
});
chrome.runtime.onStartup.addListener(openDashboard);

// Only the installed host can supply desktop rules. Never send URLs to it.
let port;
function connect() {
  if (port) return;
  port = chrome.runtime.connectNative("org.afterglow.desktop");
  const current = port;
  let previous, timer;
  current.onDisconnect.addListener(() => {
    void chrome.runtime.lastError;
    clearTimeout(timer);
    port = null;
    chrome.storage.local.set({ linked: false });
    chrome.alarms.create("reconnect", { delayInMinutes: 0.5 });
  });
  current.onMessage.addListener(async policy => {
    const value = JSON.stringify(policy);
    if (previous !== value) {
      await chrome.storage.local.set({ desktop: policy, linked: !!policy.online });
      await refresh();
      previous = value;
    }
    const {ruleError} = await chrome.storage.local.get("ruleError");
    if (ruleError) previous = null;
    timer = setTimeout(() => {
      if (port === current) current.postMessage(ruleError ? "poll" : "applied");
    }, 2000);
  });
  current.postMessage("poll");
}
chrome.alarms.onAlarm.addListener(alarm => {
  if (alarm.name === "reconnect") connect();
});
chrome.runtime.onMessage.addListener(msg => { if (msg === "connect") connect(); });
connect();
