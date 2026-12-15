import "@fontsource-variable/outfit";
import "./style.css";
import "./coast.js";
import { waves } from "./audio";
import {
  createIcons,
  Sunset,
  ShieldCheck,
  Inbox,
  ChartNoAxesColumn,
  Maximize,
  Minimize,
  Languages,
  Play,
  Pause,
  RotateCcw,
  SlidersHorizontal,
  Pencil,
  Plus,
  X,
  ArrowUpRight,
  Waves,
  Volume2,
  Check,
  Clock3,
  Trash2,
  Timer,
  ChevronRight,
} from "lucide";
const icons = {
  Sunset,
  ShieldCheck,
  Inbox,
  ChartNoAxesColumn,
  Maximize,
  Minimize,
  Languages,
  Play,
  Pause,
  RotateCcw,
  SlidersHorizontal,
  Pencil,
  Plus,
  X,
  ArrowUpRight,
  Waves,
  Volume2,
  Check,
  Clock3,
  Trash2,
  Timer,
  ChevronRight,
};
const $ = (q) => document.querySelector(q),
  icon = (name) => '<i data-lucide="' + name + '"></i>';
const ext = location.protocol === "chrome-extension:";
let protection = {};
const key = "afterglow-v1",
  dialog = $("dialog");
const read = () =>
  JSON.parse(localStorage.getItem(key)) || {
    en: false,
    mode: 0,
    times: [25, 5, 15],
    left: null,
    end: 0,
    task: "",
    history: [],
    later: [],
    sites: [
      "youtube.com",
      "bilibili.com",
      "x.com",
      "instagram.com",
      "reddit.com",
      "douyin.com",
    ],
  };
let s = read(),
  playing = false,
  toastId;
const t = (cn, en) => (s.en ? en : cn);
const esc = (v) =>
  String(v)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll('"', "&quot;");
const modes = () => [
  t("专注", "Focus"),
  t("短休息", "Short break"),
  t("长休息", "Long break"),
];
const button = (id, content, cls = "", label = "") =>
  `<button type="button" data-act="${id}" class="${cls}" ${label ? 'title="' + label + '" aria-label="' + label + '"' : ""}>${content}</button>`;
const tool = (id, symbol, label) => button(id, icon(symbol), "tool", label);
const duration = () => s.times[s.mode] * 60;
const left = () =>
  s.end
    ? Math.max(0, Math.ceil((s.end - Date.now()) / 1000))
    : (s.left ?? duration());
const count = () => (s.later.length ? "<b>" + s.later.length + "</b>" : "");
function save() {
  localStorage.setItem(key, JSON.stringify(s));
  if (ext)
    chrome.storage.local.set({ until: s.mode ? 0 : s.end, sites: s.sites });
}
function showToast(msg) {
  $("output").textContent = msg;
  clearTimeout(toastId);
  toastId = setTimeout(() => ($("output").textContent = ""), 3200);
}
function paint() {
  document.documentElement.lang = s.en ? "en" : "zh-CN";
  $("header").innerHTML = `<div class="brand">${icon("Sunset")}Afterglow</div>
  <nav>${button("guard", icon("ShieldCheck") + (ext ? t("网站防护", "Blocklist") : t("安装指南","Setup")))}
  ${button("later", icon("Inbox") + t("稍后再看", "Later") + count())}
  ${button("history", icon("ChartNoAxesColumn") + t("专注记录", "Activity"))}</nav>
  <div class="tools">${tool("lang", "Languages", t("English", "中文"))}${tool("full", document.fullscreenElement ? "Minimize" : "Maximize", t("切换全屏", "Fullscreen"))}</div>`;
  const active = s.end || s.left !== null;
  $("main").innerHTML = `<div class="switch">${modes()
    .map((label, i) =>
      button("mode" + i, label, s.mode === i ? "selected" : ""),
    )
    .join("")}</div>
  <div class="time" role="timer"></div>
  ${button("task", icon(s.task ? "Pencil" : "Plus") + "<span>" + esc(s.task || t("添加专注目标", "Add an intention")) + "</span>", "task")}
  <div class="actions">${button("toggle", icon(s.end ? "Pause" : "Play") + (s.end ? t("暂停", "Pause") : active ? t("继续", "Resume") : s.mode ? t("开始休息", "Start break") : t("开始专注", "Start focus")), "primary")}
  ${active ? tool("reset", "RotateCcw", t("重置", "Reset")) : tool("settings", "SlidersHorizontal", t("时长设置", "Duration"))}</div>`;
  $("footer").innerHTML =
    `${button("sound", icon(playing ? "Volume2" : "Waves") + t("海浪声", "Ocean waves") + "<em>" + [6, 12, 19, 10, 15, 7, 11].map((h) => '<i style="height:' + h + 'px"></i>').join("") + "</em>", playing ? "playing" : "")}
  ${button("guard", '<i class="dot"></i>' + (ext ? (protection.ruleError ? t("规则应用失败","Rule error") : protection.applied?.length ? t("防护中", "Blocking") : protection.linked ? t("桌面已连接","Desktop linked") : t("独立扩展", "Standalone")) : t("安装桌面端", "Get desktop")) + icon("ChevronRight"))}`;
  createIcons({ icons });
  tick();
}
function tick() {
  const n = left();
  if (s.end && n === 0) {
    if (!s.mode)
      s.history.unshift({ at: s.end, minutes: s.times[0], task: s.task });
    s.end = 0;
    s.left = null;
    save();
    paint();
    if (!dialog.open)
      panel(
        t("本轮已完成", "Session complete"),
        "<p>" +
          modes()[s.mode] +
          " · " +
          duration() / 60 +
          " min</p>" +
          button(
            "later",
            icon("Inbox") + t("查看稍后再看", "Review later") + count(),
            "wide",
          ) +
          button(
            "next",
            s.mode
              ? t("返回专注", "Return to focus")
              : t("短休息", "Short break"),
            "wide accent",
          ),
      );
    else showToast(t("本轮已完成", "Session complete"));
    return;
  }
  const stamp = [Math.floor(n / 60), n % 60]
    .map((x) => String(x).padStart(2, "0"))
    .join(":");
  if ($(".time").textContent !== stamp) {
    $(".time").innerHTML = stamp
      .split("")
      .map((v) => "<span>" + v + "</span>")
      .join("");
    document.title = stamp + " · Afterglow";
  }
}
function panel(title, content, submit) {
  dialog.innerHTML =
    "<form><h2>" +
    title +
    tool("close", "X", t("关闭", "Close")) +
    "</h2>" +
    content +
    "</form>";
  $("form").onsubmit = (e) => {
    e.preventDefault();
    submit?.();
  };
  createIcons({ icons });
  if (!dialog.open) dialog.showModal();
  dialog.scrollTop = 0;
  $("input")?.focus();
}
function confirmReset(action) {
  if (!s.end && s.left === null) return action();
  panel(
    t("结束当前计时？", "End this session?"),
    "<p>" +
      t(
        "未完成的时间不会计入专注记录。",
        "Unfinished time will be discarded.",
      ) +
      "</p>" +
      button("close", t("取消", "Cancel"), "wide") +
      '<button class="wide accent">' +
      t("结束计时", "End session") +
      "</button>",
    action,
  );
}
function switchTo(i) {
  dialog.close();
  s.mode = i;
  s.end = 0;
  s.left = null;
  save();
  paint();
}
function parseURL(value) {
  try {
    const url = new URL(value.includes("://") ? value : "https://" + value);
    if (
      /^https?:$/.test(url.protocol) &&
      !url.username &&
      !url.password &&
      /^[a-z0-9-]+(\.[a-z0-9-]+)+$/i.test(url.hostname)
    )
      return url;
  } catch {}
}
function invalid() {
  const input = $("input");
  input.setCustomValidity(t("请输入有效网址", "Enter a valid URL"));
  input.reportValidity();
  input.oninput = () => input.setCustomValidity("");
}
const submit = (label) => '<button class="wide accent">' + label + "</button>";
function guide() {
  panel(t("开始使用余晖", "Set up Afterglow"),
    "<p>" + t("Windows 桌面端在托盘运行，关闭网页后仍能计时、限制应用和处理助手申请。","The Windows tray app keeps timers, app limits and agent requests working when your browser closes.") + "</p>" +
    '<a class="download" href="https://github.com/Charlie929-dot/afterglow/releases/latest/download/Afterglow-Windows-x64.zip">' +
    t("下载 Windows 桌面端","Download for Windows") + "</a><p>" +
    t("解压后运行 Install.cmd。在「防护」中添加应用，保存并开始专注。需要网站防护时点「连接浏览器」。","Extract the ZIP and run Install.cmd. Choose apps in Rules, save, then start focus. Use Connect browser for website blocking.") +
    "</p>" + button("copySetup", t("复制给 Personal Agent 的部署指令","Copy instructions for my agent"), "wide") +
    button("webOnly", t("仅使用网页计时","Use the web timer only"),"wide") +
    button("guideLanguage",t("English","中文"),"wide"));
}
function guard() {
  if (!ext) return guide();
  chrome.runtime.sendMessage("connect").catch(()=>{});
  const linked = protection.linked && protection.desktop?.online;
  panel(
    t("网站防护", "Blocklist"),
    "<p>" +
      (linked ? t("桌面规则已连接。在余晖桌面端的「防护」中编辑。","Desktop linked. Edit these domains in Desktop → Rules.") +
        "<br>" + esc(protection.desktop.sites.join(" · ")) :
        t("桌面未连接。请在 Windows 启动余晖，或在此独立计时。","Desktop offline. Start Afterglow on Windows or run a browser session here.")) +
      "</p><p>" + t("以下清单用于本浏览器计时。两边同时专注时合并拦截，暂停一边不会取消另一边。","This list applies to browser sessions. Both lists apply when both timers run.") +
      "</p>" +
      '<div class="entry"><input placeholder="example.com" required maxlength="255"><button class="accent">' +
      t("添加", "Add") +
      "</button></div>" +
      s.sites
        .map(
          (site, i) =>
            '<div class="line"><span>' +
            esc(site) +
            "</span>" +
            tool("del" + i, "X", t("移除", "Remove")) +
            "</div>",
        )
        .join(""),
    () => {
      const url = parseURL($("input").value.trim());
      if (!url) return invalid();
      s.sites = [...new Set([url.hostname.replace(/^www\./, ""), ...s.sites])];
      save();
      guard();
    },
  );
}
function later() {
  panel(
    t("稍后再看", "Later"),
    "<p>" +
      t(
        "先收下链接或念头，专注结束后再回来。",
        "Park a link or a thought until your focus session ends.",
      ) +
      "</p>" +
      button(
        "add",
        icon("Plus") + t("暂存一个念头", "Save a thought"),
        "wide accent",
      ) +
      s.later
        .map(
          (item, i) =>
            '<div class="line"><span>' +
            esc(item.note || new URL(item.url).hostname) +
            (item.url ? "<small>" + esc(item.url) + "</small>" : "") +
            "</span>" +
            (item.url
              ? tool("open" + i, "ArrowUpRight", t("打开", "Open"))
              : "") +
            tool("done" + i, "Check", t("完成并移除", "Done and remove")) +
            "</div>",
        )
        .join(""),
  );
}
function capture(link = "") {
  const site = link ? new URL(link).hostname : "";
  panel(
    link ? t("先放一放", "It can wait") : t("暂存念头", "Save a thought"),
    (link
      ? "<p>" +
        esc(site) +
        " · " +
        t("专注防护", "Focus protection") +
        "</p>"
      : "") +
      '<input id="url" maxlength="4096" placeholder="' +
      t("网址（可选）", "Link (optional)") +
      '" value="' +
      esc(link) +
      '">' +
      '<input id="note" maxlength="160" placeholder="' +
      t("你想到什么？", "What’s on your mind?") +
      '">' +
      submit(t("存到稍后再看", "Save for later")) +
      button("close", t("返回专注", "Back to focus"), "wide"),
    () => {
      const value = $("#url").value.trim(),
        url = parseURL(value),
        note = $("#note").value.trim();
      if (value && !url) return invalid();
      if (!value && !note) return $("#note").focus();
      s.later.unshift({ note, url: url?.href || "" });
      save();
      dialog.close();
      paint();
      showToast(t("已存入稍后再看", "Saved for later"));
    },
  );
  if (link) $("#note").focus();
}
function historyPanel() {
  const today = new Date().toDateString();
  const total = s.history
    .filter((item) => new Date(item.at).toDateString() === today)
    .reduce((sum, item) => sum + item.minutes, 0);
  panel(
    t("专注记录", "Activity"),
    "<p>" +
      t("今日专注", "Today") +
      "</p><strong>" +
      total +
      " min</strong>" +
      (s.history.length
        ? s.history
            .map(
              (item) =>
                '<div class="line"><span>' +
                esc(item.task || t("自由专注", "Focus")) +
                "<small>" +
                new Date(item.at).toLocaleString() +
                "</small></span>" +
                item.minutes +
                " min</div>",
            )
            .join("")
        : "<p>" +
          t(
            "完成第一轮专注后，记录会出现在这里。",
            "Your first completed session will appear here.",
          ) +
          "</p>"),
  );
}
const actions = {
  guideLanguage() { actions.lang(); guide(); },
  webOnly() { localStorage.setItem("afterglow-onboarded","1"); dialog.close(); },
  async copySetup() {
    const line = t("帮我部署这个 ","Deploy this for me ") + "https://github.com/Charlie929-dot/afterglow";
    try {
      await navigator.clipboard.writeText(line);
      dialog.querySelector('[data-act="copySetup"]').textContent=t("已复制，粘贴到助手对话即可","Copied. Paste it into your agent chat.");
    } catch { window.prompt(t("复制这条指令","Copy this instruction"),line); }
  },
  lang() {
    s.en = !s.en;
    save();
    paint();
  },
  full() {
    (document.fullscreenElement
      ? document.exitFullscreen()
      : document.documentElement.requestFullscreen()
    ).catch(() => showToast(t("无法全屏", "Fullscreen unavailable")));
  },
  sound() {
    playing = waves();
    paint();
  },
  toggle() {
    if (s.end) {
      s.left = left();
      s.end = 0;
    } else {
      s.end = Date.now() + left() * 1000;
      s.left = null;
    }
    save();
    paint();
  },
  reset() {
    confirmReset(() => switchTo(s.mode));
  },
  next() {
    switchTo(s.mode ? 0 : 1);
  },
  close() {
    dialog.close();
  },
  task() {
    panel(
      t("专注目标", "Intention"),
      '<input maxlength="80" value="' +
        esc(s.task) +
        '" placeholder="' +
        t("这段时间，你想完成什么？", "What will you work on?") +
        '">' +
        submit(t("保存", "Save")),
      () => {
        s.task = $("input").value.trim();
        dialog.close();
        save();
        paint();
      },
    );
  },
  settings() {
    panel(
      t("计时时长", "Duration"),
      modes()
        .map(
          (m, i) =>
            "<label>" +
            m +
            '<input type="number" required min="1" max="99" value="' +
            s.times[i] +
            '"> min</label>',
        )
        .join("") + submit(t("保存", "Save")),
      () => {
        s.times = Array.from(
          dialog.querySelectorAll("input"),
          (el) => +el.value,
        );
        switchTo(s.mode);
      },
    );
  },
  guard,
  later,
  history: historyPanel,
  add() {
    capture();
  },
};
document.addEventListener("click", (e) => {
  if (e.target === dialog) {
    dialog.close();
    return;
  }
  const id = e.target.closest("button")?.dataset.act;
  if (!id) return;
  if (actions[id]) return actions[id]();
  const [, kind, num] = id.match(/^(\D+)(\d+)$/),
    i = +num;
  if (kind === "mode" && s.mode !== i) confirmReset(() => switchTo(i));
  if (kind === "del") {
    s.sites.splice(i, 1);
    save();
    guard();
  }
  if (kind === "done") {
    s.later.splice(i, 1);
    save();
    paint();
    later();
  }
  if (kind === "open") {
    const url = parseURL(s.later[i].url);
    if (
      ext &&
      url &&
      (protection.applied || []).some(
        (site) => url.hostname === site || url.hostname.endsWith("." + site),
      )
    ) {
      panel(
        t("仍在专注中", "Still focusing"),
        "<p>" +
          t(
            "这个网站还在防护清单中，休息时再来看看吧。",
            "This site is still blocked. Come back during your break.",
          ) +
          "</p>" +
          button("later", t("返回清单", "Back to list"), "wide accent"),
      );
    } else if (url) window.open(url.href, "_blank", "noopener,noreferrer");
  }
});
document.addEventListener("keydown", (e) => {
  if (
    !dialog.open &&
    e.code === "Space" &&
    !e.repeat &&
    !e.target.closest("button")
  ) {
    e.preventDefault();
    actions.toggle();
  }
});
document.addEventListener("fullscreenchange", paint);
addEventListener("storage", (e) => {
  if (e.key === key) {
    s = read();
    paint();
    if (dialog.open) dialog.close();
  }
});
paint();
if (ext) {
  const update = async () => {
    protection = await chrome.storage.local.get(["desktop","linked","applied","ruleError"]);
    paint();
  };
  chrome.storage.onChanged.addListener(update);
  update();
} else if (!localStorage.getItem("afterglow-onboarded")) guide();
setInterval(tick, 250);
if (location.hash.startsWith("#later=")) {
  const url = parseURL(location.hash.slice(7));
  history.replaceState(null, "", location.pathname);
  if (url) capture(url.href);
}
