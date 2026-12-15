const home = chrome.runtime.getURL("index.html");
chrome.action.onClicked.addListener(() => chrome.tabs.create({ url: home }));
async function sync() {
  const { until, sites } = await chrome.storage.local.get(["until", "sites"]);
  const active = until > Date.now() && sites?.length;
  await chrome.declarativeNetRequest.updateDynamicRules({
    removeRuleIds: [1],
    addRules: active
      ? [
          {
            id: 1,
            priority: 1,
            condition: {
              requestDomains: sites,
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
  if (active) await chrome.alarms.create("end", { when: until });
  else await chrome.alarms.clear("end");
}
let pending = Promise.resolve();
function refresh() {
  pending = pending.then(sync, sync);
}
chrome.storage.onChanged.addListener(refresh);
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
