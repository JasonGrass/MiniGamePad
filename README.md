<img src="assets/gamepad.png" alt="" width="88" align="right">

# GamePad

[![GitHub Release](https://img.shields.io/github/v/release/JasonGrass/MiniGamePad?label=Release)](https://github.com/JasonGrass/MiniGamePad/releases)
[![MIT License](https://img.shields.io/badge/license-MIT-blue)](LICENSE.txt)

GamePad 是一款适用于 Windows 的全屏 NES（红白机）游戏库。用手柄浏览封面、查看上次游玩的画面，选好游戏后即可通过 Mesen 2 启动或继续游戏。

**[下载安装包](https://github.com/JasonGrass/MiniGamePad/releases)** · [用户指南](#用户指南) · [常见问题](#常见问题) · [开发者指南](#开发者指南)

## 用户指南

### 安装前准备

GamePad 不附带模拟器、游戏或存档。请准备好以下内容。

| 项目 | 要求 |
| --- | --- |
| 系统 | Windows 10 2004（内部版本 19041）或更高版本，x64 |
| 运行环境 | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)，选择 Windows x64 桌面运行时 |
| 模拟器 | [Mesen 2](https://github.com/SourMesen/Mesen2/releases)，解压到独立目录，保留完整文件 |
| 游戏 | 你有权使用的 `.nes` 文件。如为压缩包，请先解压 |

### 启动第一个游戏

1. 打开 [GitHub Releases](https://github.com/JasonGrass/MiniGamePad/releases)，在 **Assets** 中下载以 `-win-x64-Setup.exe` 结尾的安装包，运行并按提示安装。默认安装到当前用户目录，无需管理员权限。
2. 打开 GamePad，按 **F2** 进入「设置 → 游戏目录」，点击「添加目录」，选中存放 `.nes` 文件的文件夹。可以添加多个目录，每个目录都能单独设置是否扫描子目录。
3. 切换到「模拟器」，确认自动识别的 `Mesen.exe` 来自你刚才解压的目录，或点击「浏览」手动选择。「最近进度目录」通常留空即可。
4. 点击「保存设置」。回到游戏库，选中游戏后按 **Enter** 或手柄 **A** 启动。用鼠标时，单击选中，双击启动。

### 浏览与继续游戏

- **开机自启动**。默认关闭。在「设置 → 常规」勾选「开机自启动」并保存，下次登录 Windows 时会自动打开 GamePad。取消勾选并保存即可关闭。
- **全屏时自动获取和恢复焦点**。默认开启。全屏游戏库每 2 秒检查一次，失去焦点时会尝试回到前台。运行游戏、选择文件或文件夹、窗口最小化时暂停。切到其他 Windows 虚拟桌面后，游戏库会暂停自动聚焦，退出游戏时也不会抢走焦点。若需用 Alt + Tab 切换到同一桌面的其他程序，可在「设置 → 常规」取消勾选并保存。
- **版本与项目主页**。在「设置 → 关于」查看当前版本，或打开 GitHub 项目主页。
- **切换布局**。在「设置 → 常规 → 外观布局」选择「封面网格」以同时浏览多款游戏，或选择「大图预览」放大当前游戏画面。
- **收藏游戏**。选中游戏后按手柄 **X**，或右键点击封面选择「收藏」。封面右上角会显示金色星标。再次按 **X** 或选择「取消收藏」即可移除星标，浏览时游戏位置保持不变。
- **首页排序**。启动 GamePad 或正常退出游戏返回首页时，最近收藏的游戏排在最前。其他游戏按最近游玩时间从新到旧排列，没有游玩记录的游戏按名称排在最后。
- **查看封面和进度**。列表优先显示手动指定的封面。首次启动或选择「重新开始」时，GamePad 会在前 15 秒内尝试选取稳定画面。未成功时保留已有封面，或暂用候选画面。下次全新启动时会重试，截图策略升级后也会重新选图。继续游戏不会触发截图。详情区优先显示最近进度的截图。
- **更换封面**。使用鼠标或键盘选择右键菜单或首页的「更换封面」，支持 JPG、JPEG、PNG 和 BMP 图片。用手柄确认此项时，菜单会关闭并短暂提示改用鼠标或键盘。
- **清除封面**。在游戏菜单中选择「清除封面」。手动指定的封面需要再次确认，原图文件会保留。清除后，卡片会显示占位图，下次全新启动时会重新尝试截图。最近进度和存档不受影响。
- **继续游戏**。检测到匹配的进度时，可选择「继续上次的进度」或「重新开始」。重新开始后正常退出 Mesen，新的进度可能会替换上次记录。
- **整理重复游戏**。内容相同的游戏只显示一次，原文件会保留。同名但内容不同的游戏可能使用独立运行副本，以避免存档冲突。

### 锁定与收藏备份

多人共用时，可在「设置 → 常规」勾选「锁定收藏、封面和备份」并保存。锁定默认关闭，重启后保留上次设置。锁定期间，手柄 **X**、游戏卡片菜单和更换封面按钮停用。仍可浏览、游玩、自动截图和新建备份。恢复或删除备份前，先取消锁定并保存，再打开设置。

在「设置 → 收藏备份」输入名称，留空则使用当前日期时间。选择「新建备份」即可保存一份独立的收藏列表。备份按时间从新到旧排列，同名备份可以并存。

| 操作 | 效果 |
| --- | --- |
| 合并恢复 | 补回缺失的收藏，保留已有收藏及其收藏时间 |
| 完整还原 | 确认新增和移除数量后，恢复到备份时的收藏列表和收藏时间 |
| 删除 | 确认后仅删除所选备份，当前收藏不变 |

**备份操作立即生效。** 按 **B** 或取消设置不会撤销已完成的操作。恢复只修改收藏，游戏文件、封面、存档和最近游玩记录不受影响。

### 键盘与手柄

| 操作 | 键盘与鼠标 | XInput 手柄 |
| --- | --- | --- |
| 移动选择 | 方向键 | 十字键或摇杆 |
| 启动游戏、确认 | Enter | A |
| 打开选中游戏的菜单 | 右键点击游戏卡片 | RB 或 RT |
| 选择菜单项、确认、关闭菜单 | ↑ ↓、Enter、Esc | 方向键或摇杆、A、B |
| 收藏或取消收藏 | — | X |
| 返回、清空搜索 | Esc | B |
| 打开设置 | F2 | Start |
| 保存设置 | Ctrl + S | Start |
| 搜索游戏名或标签 | Ctrl + F | — |
| 重新扫描全部游戏 | F5 | — |
| 移到电源按钮 | 在游戏首行按 ↑ | Y 或在首行向上 |
| 请求退出本次启动的 Mesen | 在模拟器窗口按 Alt + F4 | 3 秒内双击 Guide |

在电源按钮上按 **A** 打开菜单，可选择「退出 GamePad」或「关闭电脑」。关机需要再次确认，默认选中「取消」。按 **B** 可从工具栏返回游戏列表。

### 常见问题

**安装后无法启动？** 运行 `dotnet --list-runtimes`，检查是否列出 `Microsoft.WindowsDesktop.App 10.0.x`。如果缺少这一项，请安装上方列出的 x64 桌面运行时。

**游戏没有出现在列表里？** 确认文件已解压、扩展名为 `.nes`，并检查所在目录是否在扫描范围内。按 **F5** 重新扫描。内容相同的副本会合并显示。

**没有出现继续游戏的选项？** 先正常退出 Mesen，再从 GamePad 启动游戏。若仍未识别进度，请在「设置 → 模拟器」中将「最近进度目录」指向 Mesen 实际使用的 `RecentGames` 文件夹。不要选择 `SaveStates`。此设置只影响 GamePad 的读取位置，不会移动存档。

**手柄没有响应？** 打开「设置 → 输入与诊断」，查看连接槽位并按 **A** 测试。GamePad 支持 XInput 热插拔。仅支持 DirectInput 的设备需要相应驱动。若只有 Guide 键无效，系统可能未提供所需的扩展接口，可改用 **Alt + F4** 退出模拟器。

### 数据与备份

在资源管理器地址栏输入 `%LOCALAPPDATA%\Jgrass\GamePad` 可打开数据目录。**备份时请同时保留 `history.json`、`roms/` 和 Mesen 的存档及最近进度。** 游戏原文件和手动指定的封面也需单独保存。

| 文件或目录 | 内容 |
| --- | --- |
| `gamepad.toml`、`game_list.toml` | 游戏目录、布局、模拟器设置及自定义名称、标签和封面 |
| `history.json`、`roms/` | 收藏与游玩记录、存档归属和同名游戏的运行副本 |
| `backups/favorites/` | 手动创建的收藏备份，每份独立保存为一个 JSON 文件 |
| `cache/index.json` | 游戏扫描索引 |
| `cache/covers/`、`cache/recent/` | 固定封面和最近进度截图缓存 |
| `Logs/` | 运行日志，也可从「输入与诊断」打开 |

## 开发者指南

GamePad 使用 C#、WPF 和 .NET 10。请在 Windows 上安装 [.NET 10 SDK](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)。如使用 Visual Studio，请打开 [GamePad.App.slnx](GamePad.App.slnx)，将 `GamePad.App` 设为启动项目。

### 本地构建与测试

在仓库根目录打开 PowerShell，依次执行以下命令。

```powershell
# 还原依赖并构建 Debug 解决方案
./build/Build.ps1

# 运行自动化测试
dotnet test tests/GamePad.Tests --no-restore

# 启动应用
dotnet run --project src/GamePad.App --no-build
```

如需用手柄验证电源菜单导航，可在 Debug 构建后运行 `dotnet run --project tests/GamePad.InputSmoke --no-build`。该测试使用临时游戏库，只记录模拟关机请求。

### 项目结构

| 路径 | 职责 |
| --- | --- |
| [GamePad.App](src/GamePad.App) | 应用入口与资源 |
| [GamePad.UI](src/GamePad.UI)、[GamePad.Interactive](src/GamePad.Interactive) | WPF 视图与交互逻辑 |
| [GamePad.Business](src/GamePad.Business) | 游戏扫描、去重、进度管理和模拟器启动，参见[配置示例](src/GamePad.Business/Config/config.demo.toml) |
| [GamePad.Controller](src/GamePad.Controller)、[GamePad.Foundation](src/GamePad.Foundation) | 手柄输入与基础设施 |
| [tests/](tests/) | 自动化测试与手柄交互测试 |
| [assets/](assets/)、[build/](build/) | 图标原稿、构建和安装脚本 |

### 构建发布版与安装包

仅构建 Release 版本可运行 `./build/Build.ps1 -Configuration Release`。

生成安装包还需安装 Inno Setup 7 及简体中文语言文件。双击 [build/Package.bat](build/Package.bat)，或在 PowerShell 中运行以下命令。

```powershell
./build/Build.ps1 -Package
```

脚本会将依赖系统运行时的发布文件写入 `artifacts/publish/win-x64-<批次>/`，再通过 [GamePad.iss](build/GamePad.iss) 生成 `artifacts/installer/*-Setup.exe`。若未自动找到编译器，可用 `-IsccPath` 指定 `ISCC.exe` 的完整路径。

### 反馈与贡献

欢迎通过 [Issues](https://github.com/JasonGrass/MiniGamePad/issues) 报告问题或提出建议。报告故障时，请附上 Windows、GamePad 和 Mesen 版本、复现步骤、预期结果与实际表现。如需附上日志，请先隐去用户名和私人路径。

提交 Pull Request 时，请说明改动目的和验证方式。涉及界面的改动可附截图。请勿提交游戏文件、个人存档或本机构建产物。

## 许可证

GamePad 采用 [MIT 许可证](LICENSE.txt)。
