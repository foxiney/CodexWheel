# Changelog

## 1.1.0

- 选择滚动 1、2 或 3 格缩放一级，可反转方向，也能切换到小键盘快捷键。设置保存在当前用户目录中。
- 增加中英文控制面板、托盘暂停与继续，以及 `--tray` 静默启动参数。
- 通过前台窗口事件和进程间信号更新状态，取消后台定时轮询。严格检查窗口类、应用包和进程，避免把浏览器标签或命令行当作桌面应用。
- 限制单条滚轮消息引发的缩放次数，修复焦点变化和按键只发送了一半时的处理。
- 提供本地构建脚本、双架构测试、GitHub Actions 和 SHA-256 校验文件。

**升级方式**　先从托盘退出 1.0 版，再启动新版。新版与旧版共用单实例标识。

### English

- Added one, two or three notches per step, optional reversed scrolling and numpad shortcuts. Settings persist per user.
- Added a bilingual control panel and `--tray` startup. Foreground events and instance signals replace periodic polling.
- Tightened window and package checks, bounded per-message zoom bursts and improved handling of focus changes and partial input delivery.
- Added offline builds, dual-architecture checks, GitHub Actions and SHA-256 checksums.

Exit version 1.0 from the tray before running the new executable.

## 1.0.0

Initial Windows tray utility with foreground-only Ctrl + wheel zoom, precision wheel accumulation and pause controls.
