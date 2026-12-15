# Afterglow · 余晖

Windows 桌面上的专注计时器。选好这段时间想避开的应用，开始专注。再切到这些窗口时，余晖会提醒你，留出 5 秒后将窗口最小化。需要继续使用时，可以收尾、暂停，或把原因和所需时间交给已配对的助手。

**[下载 Windows x64 安装包](https://github.com/Charlie929-dot/afterglow/releases/latest/download/Afterglow-Windows-x64.zip)**　[校验文件](https://github.com/Charlie929-dot/afterglow/releases/latest/download/Afterglow-Windows-x64.zip.sha256)　[English](#english)

解压 ZIP，运行 **Install.cmd**。安装完成后从桌面或开始菜单打开余晖。需要 Windows x64 和 .NET Framework 4.8。安装包未做商业代码签名。桌面版无需 Node.js、浏览器、账号或管理员权限。

也可以对 Personal Agent 说一句话

> 帮我部署这个 https://github.com/Charlie929-dot/afterglow

[给助手的安装与验收指引](AGENTS.md)

![余晖 Windows 桌面](preview-desktop-zh.png)

## 开始第一轮

1. 打开「防护」。从正在运行的窗口中选一个容易分心的应用，也可以填写进程名。保存后返回首页。初次安装不会限制任何桌面应用。
2. 写下目标，点「开始专注」。可以打开海浪声。关闭窗口后，计时和规则继续在托盘运行。点托盘图标回来，右键可暂停或退出。
3. 重新打开受限应用时，Windows 通知会提示即将最小化。你有 5 秒切走。窗口最小化后可以选择「收尾 60 秒」，每轮一次。余晖不会结束进程或保存那个应用的文件。
4. 在「稍后」输入笔记或网址。完成专注后会提示休息。在「记录」查看最近一周的完成时间。重启后仍按原定截止时间结算。

## 哪些规则仍在生效

| 情况 | 结果 |
| --- | --- |
| 专注计时中 | 限制所选应用和已连接浏览器中的指定网站 |
| 暂停、休息、重置 | 解除这一轮计时产生的限制 |
| 安静时段 | 继续限制所选应用与网站，可以跨午夜 |
| 每日共享额度用完 | 所选应用当天继续受限，网站不计入额度。0 表示不限 |
| 已签名的临时放行 | 只放行申请对应的应用，到期恢复。当前只保留一项放行 |
| 托盘退出 | 停止桌面执行，已连接的扩展会收到离线状态。扩展自己的计时仍独立生效 |

应用额度按前台窗口每秒采样，休眠、后台和已放行的应用不计费。本地午夜重置。锁屏、提权窗口和独占全屏可能影响窗口检测或最小化。应用和网站清单由本人管理，可随时暂停或退出。它不提供防卸载、全机封锁或强制家长控制。

## 可选的网站防护

在桌面端点「连接浏览器 → 打开扩展文件夹」。在 Chrome 的 `chrome://extensions` 或 Edge 的 `edge://extensions` 开启开发者模式，选「加载已解压的扩展程序」，选择已打开的 Extension 文件夹。检查桌面底部是否出现「扩展已确认规则」。加载扩展需要你在浏览器里确认。

扩展只处理本配置中命中清单的 HTTP(S) 顶层新导航和子域名。已打开的页面和站内单页路由可能继续可用。桌面清单与独立浏览器计时清单取并集。命中后可保存网址和理由，查询参数可能带有敏感信息，保存前可编辑。扩展的稍后清单、任务和历史只在该浏览器配置中保存。连接器只传递桌面规则和确认信号。

第一版的专注浏览器仍可通过源码目录里的 `npm run browser` 启动，需要 Node.js 24 和联网下载 Chrome for Testing。保留旧版 Profile 文件夹即可保留原有记录。网页适合仅计时，首次打开提供安装入口。

[中文安装引导](preview-guide-zh.png) · [中文拦截](preview-capture-zh.png) · [手机](preview-mobile-zh.png) · [网页](preview-zh.png)

## 可选的 Personal Agent 配对

使用 Node.js 24。在 PowerShell 中进入安装目录，执行以下命令。只在信任当前助手及其运行账户时配对。

```powershell
Set-Location "$env:LOCALAPPDATA\Afterglow\Desktop"
node agent.mjs pair
node agent.mjs config
```

将第二条 Node 命令输出的 MCP 配置合入助手客户端。重启该客户端后，在余晖的「助手」页选择应用、时长，填入理由提交。请助手调用 `afterglow_inbox` 读取待处理项，再使用 `afterglow_reply` 签名回复。分钟数为 0 表示拒绝。允许的时长不超过申请值，最长 60 分钟。也可以让助手通过命令行执行 `node agent.mjs inbox` 和 `node agent.mjs reply 请求ID 分钟数 "回复正文"`。

当前按需收件，提交后不会自动呼叫模型。助手离线时请求留在本机。批准必须在签发后 5 分钟内送达，过期、篡改或重复回复无效。签名用于核对助手回复，普通聊天文本不会触发放行。

默认本地配对将私钥存入助手账户的 `~/.afterglow-agent/signer.pem`。同一系统账户下的其他进程也可能读取或更改文件。需隔离时在助手侧指定独立的 AFTERGLOW_KEYS 和 AFTERGLOW_INBOX 目录，仅交换 assistant.xml、inbox.json 和 answer-*.json，传输由双方自行配置。不要分享私钥、整个数据目录或浏览器配置。丢失密钥时先停用旧助手，退出余晖，备份并移出旧公钥，重新配对后核对指纹。

## 更新、排查和卸载

- 更新请保存草稿后运行新版 Install.cmd。安装器退出旧版并替换客户端。原有浏览器扩展需要点一次重新加载。
- 网站未连接时检查余晖是否运行，扩展是否从 `%LOCALAPPDATA%\Afterglow\Desktop\Extension` 加载。重新加载扩展，等待数秒。若仍未恢复，重新运行安装器修复当前用户的 Chrome / Edge 原生连接器。
- 应用没有被限制时，核对「防护」中实际前台进程名、是否在休息、放行截止时间和托盘运行状态。默认不会启动任何计时或开机自启。
- 数据在 `%LOCALAPPDATA%\Afterglow\Data`。退出后备份整个目录。state.json 读取失败时客户端会尝试上次备份 state.json.bak。数据为本地明文。
- 卸载先在浏览器移除扩展，再在解压目录执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1`。卸载保留 Data、助手密钥和旧版 Profile。

## 从源码运行

Windows PowerShell 执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -DesktopOnly` 可离线编译并安装原生端。有 Node.js 24 时运行 `npm.cmd run deploy` 同时构建浏览器扩展。运行 `npm.cmd start` 打开已安装的客户端。

- `desktop/build.ps1 -Preview` 编译并检查规则、签名、过期及重放，生成中英文原生预览。
- `desktop/integration.ps1` 在独立临时配置中测试前台测试窗口最小化、MCP 签名和桌面核验。需解锁桌面并让测试窗口保持前台。
- `npm run package` 输出 ZIP 与 SHA-256。先执行 `npm ci --ignore-scripts`。
- `npm run browser -- --check` 在临时配置中自测扩展。网页回归使用 `npm run preview` 配合 Python Playwright 的 `python verify.py`，可设置 CHROMIUM 指向已安装的 Chrome for Testing。

## English

[Download Afterglow for Windows x64](https://github.com/Charlie929-dot/afterglow/releases/latest/download/Afterglow-Windows-x64.zip). Extract it, run Install.cmd and switch to English using EN. Choose applications in Rules, save and start a session. Selected windows minimize after five seconds. Closing the dashboard keeps the client in the tray. Right-click the tray icon to quit. Quiet hours and shared daily budgets apply independently of the timer. Browser protection requires loading the unpacked extension. The optional Node.js agent signs time-limited replies to local requests. This is a voluntary focus tool.

[Desktop](preview-desktop-en.png) · [Setup](preview-guide-en.png) · [Web](preview-en.png) · [Mobile](preview-mobile-en.png) · [Capture](preview-capture-en.png) · [MIT](LICENSE)
