# Deploy Afterglow locally

For “帮我部署这个” or “deploy this”, complete the installation in the user's desktop session. Use Git and Node.js 24 with npm. Run as the normal desktop user.

1. Use a permanent checkout of https://github.com/Charlie929-dot/afterglow on main. On Windows prefer %LOCALAPPDATA%\Afterglow\app, elsewhere ~/.afterglow/app. Reuse an existing installation. Preserve local changes and user data. Keep the same path on updates. Close the dedicated browser before upgrading, allowing the user to save work.
2. In the checkout run `npm run deploy` (PowerShell `npm.cmd run deploy`). Allow time for Chrome for Testing to download. This installs locked dependencies, builds, tests in a temporary profile, adds a Windows desktop shortcut and opens the dedicated browser. No server, admin privileges or browser settings changes are needed.
3. Check for PASS and a visible Afterglow timer. If the machine has no desktop, use `npm run deploy -- --check` and report that only the headless check ran. Never claim a working desktop until verified.
4. Give the user the installed path, the shortcut or `npm start`, and remind them to use the dedicated browser for blocking. Do not start a real session or inspect their browsing data to test.

The manifest key is public extension identity material. Never commit profiles, credentials, generated builds or dependency folders.
