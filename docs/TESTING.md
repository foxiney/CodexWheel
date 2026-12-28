# 验收指南 · Testing CodexWheel

## 自动检查 · Automated checks

在源码根目录执行 `.\build.ps1 -Test`。64 位 Windows 会分别启动 x86 和 x64 测试进程。任何测试失败都会中止构建。测试使用模拟的按键发送函数和临时设置目录，不安装鼠标钩子，不向桌面发送按键。

Run `.\build.ps1 -Test` from the source root. On 64-bit Windows the build runs both x86 and x64 tests. The tests use simulated key delivery and temporary settings files. They cover app matching, modifiers, signed wheel deltas, direction changes, timeouts, high-resolution wheels, native structure layout, interrupted key delivery and settings persistence.

## 真机检查 · Desktop checklist

发布前在真实 Windows 桌面检查下列项目。记录系统版本、Codex 版本和滚轮类型。测试前记住原来的缩放级别，完成后恢复。

Before publishing, record the Windows version, Codex version, keyboard layout and wheel type. Note the current zoom level and restore it after testing.

| 步骤 · Action | 预期结果 · Expected result |
| --- | --- |
| 点击对话后向上和向下滚动 · Scroll in a chat | 松开 Ctrl 时正常滚动 · Ordinary scrolling with Ctrl released |
| 按住左 Ctrl 或右 Ctrl，每次滚一格 · Hold either Ctrl key | 默认向上放大，向下缩小 · One zoom step per notch, up to enlarge |
| Ctrl + 0 | 由 Codex 恢复默认缩放 · Native reset still works |
| 按住 Ctrl 和 Shift 或 Alt · Add Shift or Alt | 不触发本工具的缩放 · The helper does not send a zoom key |
| 保持 Codex 在前台，将鼠标移到另一窗口 · Hover a different window | 不接管滚轮 · Wheel passes through |
| 浏览器标签名包含 Codex · Focus a browser tab titled Codex | 浏览器保持原有行为 · The browser keeps its own behavior |
| 选择 2 格，连续滚两格，然后反向 · Select two notches, then reverse | 两格缩放一次，换向清空余量 · One step per pair, direction clears the remainder |
| 反转方向并启用小键盘模式 · Reverse and use numpad mode | 提示同步更新，向上缩小 · Guide updates and up zooms out |
| 退出并重启 · Exit and reopen | 三项偏好保留，暂停状态清除 · Three preferences persist, pause resets |
| 用 `--tray` 启动，再正常启动 · Start hidden, then run normally | 同一实例显示面板 · The existing instance opens its panel |
| 关闭窗口，暂停，继续，退出 · Close, pause, resume, exit | 关闭后留在托盘，退出后图标消失 · Closing hides the panel, exiting removes the icon |
| 在不同缩放比例的显示器间移动 · Move across displays | 控件可读且能正常点击 · Controls stay readable and clickable |

如果鼠标驱动把滚动事件标记为软件注入，工具会忽略这些事件。内嵌浏览器可能处理当前的快捷键，应分别检查对话区和预览区。

Some drivers mark wheel messages as injected. The helper ignores them. Check chat and embedded web content separately because keyboard focus can change the destination of the native shortcut.

## 打包 · Release verification

```powershell
.\build.ps1 -Package
Get-Content .\dist\SHA256SUMS.txt
Get-FileHash .\dist\CodexWheel-v1.1.0-windows.zip -Algorithm SHA256
```

从同一次构建取出压缩包和校验文件，并在临时目录解压验证。检查压缩包内的程序与 `dist\CodexWheel.exe` 的 SHA-256 相同。不同时间重新编译时，编译器和 ZIP 时间戳可能造成散列值变化。

Use the ZIP and checksum file from the same build. Extract into an empty folder and compare the extracted executable against the executable entry in `SHA256SUMS.txt`. Separate builds may have different timestamps and hashes.
