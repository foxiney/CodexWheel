# CodexWheel

**按住 Ctrl，滚动鼠标，调整 Windows 版 Codex 的显示大小。** 只有 Codex 在前台且鼠标指向该窗口时才接管组合键。松开 Ctrl，滚轮照常翻页。

[English](README.en.md) · [测试指南](docs/TESTING.md) · [MIT 许可证](LICENSE)

<img src="docs/panel-zh.png" alt="CodexWheel 中文面板，显示滚轮方向、每级缩放所需格数和小键盘模式" width="452">

## 开始使用

1. 在仓库的 **Releases** 中下载 `CodexWheel-v1.1.0-windows.zip` 并解压。如果还没有发布包，可以按下方步骤从源码编译。
2. 双击 `CodexWheel.exe`。如果正在使用旧版，请先从系统托盘退出旧版。
3. 点击 Codex 对话区，鼠标停在窗口内，按住 Ctrl 并滚动。

| 默认操作 | 效果 |
| --- | --- |
| Ctrl + 滚轮向上 | 放大一级 |
| Ctrl + 滚轮向下 | 缩小一级 |
| Ctrl + 0 | 通过 Codex 自带快捷键恢复默认大小 |

缩放范围由 Codex 决定，可能包括侧边栏和其他界面元素。只想调整代码字号时，可以在 Codex 的「设置 → 外观」中单独设置。

**适用范围**　Windows 10 / 11、.NET Framework 4.8 和使用 `OpenAI.Codex` 应用包的桌面版。支持该包中的 `ChatGPT.exe` 和 `Codex.exe`。独立浏览器、VS Code 扩展和命令行版不在匹配范围内。部分版本中，包内的 ChatGPT 和 Codex 视图共用同一窗口，两者都可能响应缩放。

## 调整手感

- **每级缩放所需格数** 默认为 1 格。滚轮很灵敏时选 2 格或 3 格，连续滚动相应格数才缩放一级。换方向或停顿后会清空未凑满的格数。
- **反转滚轮方向** 让向上滚动变成缩小。面板中的操作提示会同步变化。
- **小键盘模式** 改用数字键盘的加减键发送缩放快捷键，无需实体小键盘。默认键位在当前键盘布局下无效时可以尝试。

关闭窗口或按 Esc 会收起到托盘。单击托盘图标或再次双击程序可以找回面板。右键菜单支持暂停、继续和退出。运行 `.\CodexWheel.exe --tray` 可直接进入托盘。工具不会添加开机启动项。

界面跟随 Windows 显示语言，支持中文和英文。修改选项时，工具将三项偏好写入 `%LOCALAPPDATA%\CodexWheel\settings.ini`。暂停状态只对当前进程有效。退出后删除这个文件即可重置设置。卸载时再删除解压目录即可。

## 工作原理与隐私

工具通过前台窗口事件判断何时启用鼠标钩子，核对窗口类、进程路径和应用包标识。只有操作系统报告进程无包标识时，才使用限定安装路径的后备匹配。切出 Codex 或暂停时会卸载鼠标钩子。

收到符合条件的竖向滚轮事件后，工具检查 Ctrl 和其他修饰键状态，由 Windows 发送加减快捷键。它不安装键盘钩子，不读取窗口标题、会话或剪贴板，不收集遥测，不联网，也不改动 Codex 的文件或配置。程序未进行代码签名。

## 没有缩放？

1. 点击对话区，先试 `Ctrl + =` 和 `Ctrl + -`。如果焦点在内置浏览器中，快捷键可能只会缩放网页。参见 [官方快捷键表](https://learn.chatgpt.com/docs/reference/commands)。
2. 确认面板显示「已启用」，将格数调回 1，关闭其他滚轮映射工具后重试。Shift、Alt、Win 组合以及标记为软件注入的滚轮事件会被忽略。
3. 用普通用户权限运行两个程序。权限级别不同可能导致 Windows 阻止模拟按键。如果一直显示「等待 Codex 桌面窗口」，请记录 Windows 和 Codex 的版本并提交 Issue，不要附带对话内容。

## 从源码构建

在 Windows PowerShell 5.1 或 PowerShell 7 中进入源码根目录。使用系统内置的 .NET Framework C# 编译器，不需要下载 NuGet 包。

```powershell
.\build.ps1
.\build.ps1 -Test
.\build.ps1 -Package
```

三条命令按需任选。第一条只构建 `dist\CodexWheel.exe`，第二条同时运行测试，第三条包含前两步并生成 Windows 压缩包和 `SHA256SUMS.txt`。从发布页下载后，可用 `Get-FileHash .\CodexWheel-v1.1.0-windows.zip -Algorithm SHA256` 与同一发布页面的校验值核对。

项目为独立社区工具，与 OpenAI 无隶属关系。
