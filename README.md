# Afterglow · 余晖

给自己一段安静的时间。写下这轮想完成的事，打开海浪声，开始专注。在专注浏览器里点开容易分心的网站时，可以把链接和想法留到休息再看。

**对你的 Personal Agent 说**

> 帮我部署这个 https://github.com/Charlie929-dot/afterglow

![余晖专注页面](preview-zh.png)

## 本机部署

需要 Git、Node.js 24 和有图形桌面的普通用户账户。首次联网下载 Chrome for Testing 和构建依赖。已在 Windows 上验证。给 Agent 的详细步骤见 [AGENTS.md](AGENTS.md)。

```sh
git clone https://github.com/Charlie929-dot/afterglow.git
cd afterglow
npm run deploy
```

Windows PowerShell 如限制脚本执行，请使用 `npm.cmd run deploy`。部署会构建扩展、在临时配置中测试拦截和暂停，再打开独立浏览器。Windows 会创建桌面快捷方式 **Afterglow**。以后也可在安装目录运行 `npm start`。没有后台服务、云端账号或 API 密钥。

1. 在余晖窗口点「网站防护」，按需调整默认清单。点「添加专注目标」写下任务，滑杆可设置专注、短休息和长休息时长。
2. 点「开始专注」，在**同一浏览器窗口**的新标签里工作。清单中的网站会出现「先放一放」，填入理由即可暂存。右上角可以切换英文和全屏。
3. 暂停或结束后从「稍后再看」打开链接。专注记录只计入完成的轮次。关掉标签后计时继续，可点扩展图标重新打开。

## 范围和数据

余晖是自主专注工具。它使用 Chrome 的声明式规则处理当前专注浏览器中匹配域名及子域名的 HTTP(S) 顶层导航。已有页面、站内单页切换、其他浏览器和桌面应用不受限制。没有助手签名、强制宵禁或防卸载。用户可随时修改清单和暂停。

任务、历史、清单、暂存网址和浏览器数据保存在本机独立配置中。链接可能包含查询参数，请在保存前去除敏感信息。扩展不向服务器发送这些记录。Chrome for Testing 随依赖固定版本，更新时请同步升级浏览器。建议只用于专注工作。

- Windows 配置位于 `%LOCALAPPDATA%\Afterglow\Profile`，其他平台位于 `~/.afterglow/profile`。
- 更新前彻底退出专注浏览器，在原路径执行 `git pull --ff-only` 和 `npm run deploy`。保持安装路径不变。
- 卸载时退出专注浏览器，移除安装目录和桌面快捷方式。仅在确认舍弃全部记录时移除上述 Profile。Playwright 浏览器缓存可能被其他工具共用。
- 若首次下载镜像失败，部署会重试官方源。若已打开专注浏览器但看不到计时器，从扩展菜单打开 Afterglow。仍有问题时退出该浏览器，再运行 `npm run deploy`。

## 验证与开发

`npm test` 使用临时配置验证专注、真实重定向、跨标签暂存、暂停和刷新。只检查安装时使用 `npm run deploy -- --check`。网页开发预览用 `npm run dev`，网页模式只演示拦截。需要更新截图时，构建后启动 `npm run preview`，另开终端安装 Python Playwright、执行 `python -m playwright install chromium` 和 `python verify.py`。也可用 CHROMIUM 指定现有可执行文件。

## English

Afterglow is a local focus timer with ocean audio and a read-later queue. With Node.js 24 installed, run the three commands above. The installer builds and tests the extension, then opens a separate Chrome for Testing profile. Use the language button for English. Start a session and work in that browser. Only new top-level visits to listed domains and subdomains in this profile are blocked. Pause anytime. Run `npm start` to reopen. Saved URLs may contain sensitive query strings.

[English preview](preview-en.png) · [手机中文](preview-mobile-zh.png) · [Mobile](preview-mobile-en.png) · [拦截中文](preview-capture-zh.png) · [Capture](preview-capture-en.png) · [MIT](LICENSE)
