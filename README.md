# GamePad.App

适用于 Windows 的全屏 NES 游戏库，使用 WPF 和 .NET 10，当前通过外部 Mesen 2 启动游戏。仓库不包含模拟器、游戏或个人存档。

## 开始使用

1. 运行 `GamePad-2.0.0.0-win-x64-Setup.exe`，按提示安装到当前用户目录。支持 Windows 10 2004（19041）及以上的 x64 系统。安装包自带 .NET 10 桌面运行时，无需管理员权限或导入证书。未签名的 EXE 仍可能触发 Windows 安全提示。也可以直接在完整发布目录中运行 `GamePad.App.exe`。
2. 进入右上角的「设置 → 游戏目录」，添加一个或多个游戏目录。新目录及原有目录默认包含子目录，每个目录均可单独关闭此选项。
3. 在「模拟器」中检查自动发现的 `Mesen.exe` 路径，或点击「浏览」手动选择。自动发现仅检查已配置的程序、应用所在目录、常见安装位置、下载目录、游戏目录和这些位置下名称以 Mesen 开头的一级目录。确认候选项来自可信位置，再保存设置。
4. 「最近进度目录」通常留空。程序根据模拟器旁的 `settings.json` 识别便携版，否则使用系统文档目录下的 `Mesen2/RecentGames`。如需手动设置，请指向模拟器实际使用的 `RecentGames`，与 `SaveStates` 不同。修改此字段不会移动或重定向 Mesen 的文件。
5. 在「外观布局」选择「封面网格」或「大图预览」。网格左侧显示多行游戏，右侧是当前详情。大图模式在上方放大当前画面，下方显示一行封面，可上下翻行。保存后立即生效，切换时保留仍在库中的当前选项。旧配置默认使用封面网格。

## 操作与手柄排查

| 操作 | 键盘 | 手柄 |
| --- | --- | --- |
| 移动选择 | 方向键 | 十字键或摇杆 |
| 启动、确认 | Enter | A |
| 返回、清空搜索 | Esc | B |
| 打开设置 | F2 | Start |
| 保存设置 | Ctrl+S | Start |
| 搜索游戏名或标签 | Ctrl+F | — |
| 强制重新扫描 | F5 | — |
| 请求正常退出本次启动的 Mesen | 在 Mesen 窗口按 Alt+F4 | 3 秒内双击 Guide |

单击封面选中，双击启动。搜索时左右键移动文字光标，确认输入法候选后可按 Enter 启动。设置左上角的汉堡菜单可以收起导航栏。设置中上下选择页面，右键或 Enter 进入内容，Esc 取消。手柄进入页面用右方向或 A，原生文件选择器可用鼠标和键盘。

打开「设置 → 输入与诊断」，检查连接槽位，按 A 测试输入。程序检测 4 个 XInput 槽位，支持热插拔。仅提供 DirectInput 的设备需切换到 XInput 模式或使用相应驱动。Guide 功能依赖系统提供的扩展接口。

若按键无响应，记下时间并打开该页的日志目录。查看 `gamepad-all-*.log` 中的 `XInput slot`（0 表示已连接，1167 表示该槽位未连接）、`Library window`（窗口激活状态）、`Keyboard`、`Library index`（选中项变化）和 `Launching game`。常规游玩期间不记录游戏内按键。

## 启动和截图

- 常用选项包括全屏、声音、窗口置顶和画面比例。高级区每行一个 Mesen 选项，例如 `--doNotSaveSettings`。带空格的值直接填入，无需添加外层引号。游戏路径和 `--loadLastSession` 由程序管理。高级参数需由所用 Mesen 版本支持。
- 如已有 Mesen 实例，请先关闭它，避免单实例转发到其他窗口。有匹配的进度时可选「继续上次的进度」或「重新开始」。重新开始不预先删除存档，Mesen 在正常退出时可能用新进度更新最近记录。原有的 `mesen_exit` 辅助条目不显示，也不再依赖它强制关闭模拟器。
- 游戏列表优先显示手动封面，其次显示自动生成的固定封面。已有历史的游戏可从匹配的 `.rgd` 导入一次存档截图。其他游戏在启动后最多尝试 12 秒，仅捕获本次 Mesen 窗口，等待窗口尺寸稳定，跳过黑屏或近乎纯色画面。捕获的是首张可用画面，可能包含启动标志或窗口边框，无法保证是内部第 1 帧。
- 详情区显示最近进度中的截图，读取前核对游戏路径。没有可用截图时显示固定封面或占位图。Windows 窗口捕获需要 Windows 10 1903 或更新版本及可用的图形设备。捕获失败不会阻止游玩。
- 相同内容只显示一次，不会删除原文件。启用自动补丁时计入同名的 `.ips`、`.ups` 或 `.bps`。同名但不同内容的游戏可能共用 Mesen 的文件名。启动器记录文件名归属，冲突版本使用名称唯一的运行副本。已有进度归属不明时不会直接覆盖。手动从外部启动同名原文件仍可能导致冲突。

## 数据和缓存

数据根目录为 `%LOCALAPPDATA%\Jgrass\GamePad`。旧版配置可继续使用，参见[配置示例](src/GamePad.Business/Config/config.demo.toml)。

| 位置 | 用途 |
| --- | --- |
| `gamepad.toml` | 布局、游戏目录及模拟器设置。`Layout` 可为 `CoverGrid` 或 `LargePreview`。首次修改旧文件前备份为 `gamepad.toml.bak`。编辑第一条 Mesen 配置，保留其他条目。 |
| `game_list.toml` | 兼容旧版手动名称、标签和封面，也读取旧配置中的 `[[Games]]`。以当前游戏目录决定展示范围。 |
| `history.json`、`roms/` | 手动封面路径、游戏记录、存档归属和隔离副本。请随模拟器存档一起备份。 |
| `cache/index.json` | 启动时预加载，后台按文件大小和修改时间增量计算内容摘要。手动刷新会重新校验全部内容。 |
| `cache/covers/`、`cache/recent/` | 固定封面和最近画面。移除游戏目录不会清除这些文件。 |
| `Logs/` | 应用运行日志。 |

## 工程布局

- `src/` 包含应用入口、WPF 视图、视图模型、业务逻辑、手柄输入和基础设施六个项目。
- `assets/` 保存图标原稿。`build/New-Icons.ps1` 生成应用项目的 多尺寸 ICO。
- `build/` 存放构建脚本。`Directory.Build.props` 集中设置产物路径。
- `tests/GamePad.Tests/` 使用独立的临时目录验证扫描、去重、设置、存档隔离、截图读取、导航边界及手柄输入。
- `artifacts/` 存放编译结果和安装包，由 Git 忽略。

## 构建及测试

在 Windows 上安装 .NET 10 SDK 或可面向 .NET 10 的更新 SDK。可使用支持 WPF 和 `.slnx` 的 Visual Studio 打开 `GamePad.App.slnx`，设置 `GamePad.App` 为启动项目。生成安装包需要 Inno Setup 7（含简体中文语言文件）。在仓库根目录运行以下 PowerShell 命令。

```powershell
./build/Build.ps1
dotnet test tests/GamePad.Tests --no-restore
./build/Build.ps1 -Configuration Release
./build/Build.ps1 -Package
```

- 前三条分别执行 Debug 构建、测试、Release 构建。普通构建依赖本机 .NET 10 Desktop Runtime。
- `-Package` 使用 Release 自包含发布，输出到独立的 `artifacts/publish/win-x64-<批次>/`，再由 [Inno Setup 脚本](build/GamePad.iss) 生成 `artifacts/installer/*-Setup.exe`。无需 MSIX 签名证书。可以用 `-IsccPath` 指定编译器路径。
- 完整还原依赖后可加 `-Offline`。首次自包含发布还需要下载对应的 win-x64 运行时包。
- 安装目录默认为 `%LOCALAPPDATA%\Programs\GamePad`。卸载保留用户数据，旧 MSIX 版不会自动卸载。避免同时运行两个版本。
