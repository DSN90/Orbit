# Orbit · 星环

<img src="DeskHider/Assets/Orbit.png" width="96" alt="Orbit 星环图标">

一款 Windows 桌面工具，集桌面整理、截图、窗口管理与 Codex / Claude Code 本地会话监测于一体。采用深蓝灰界面、冰蓝强调色与绿黄红状态提示，所有设置修改后自动生效。

原名 DeskHider。更名后继续沿用原有配置和截图历史，无需重新设置。

## 下载与运行

1. 安装适用于 Windows x64 的 [.NET 9 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)（Desktop Runtime）。
2. 下载 [最终版 Orbit.exe](https://gitee.com/dsn-kg/orbit/raw/main/release/Orbit.exe)，双击运行。
3. 双击系统托盘图标打开主窗口；右键托盘可显示会话悬浮球或退出。

支持 Windows 10 / 11 x64。发布文件为依赖 .NET 桌面运行时的单文件程序，不含运行时。若旧版 DeskHider 仍在运行，请先从托盘退出，再打开 Orbit。

可使用 `Get-FileHash .\release\Orbit.exe -Algorithm SHA256` 核对 [文件校验值](release/SHA256SUMS.txt)。

## 功能

### 桌面与窗口

- 桌面中键隐藏 / 显示图标，可选择同时隐藏 Windows 任务栏。
- 桌面四角圆角遮罩，可随壁纸变化采样，也可指定固定颜色。
- 桌面经典右键菜单、鼠标连点、窗口中键双击置顶。
- 开机自启、延迟最小化指定应用、窗口管理、场景与自动规则。

### 截图

- 全屏截图与区域截图直接复制图片到剪贴板，之后即可粘贴。
- 快捷键自定义，支持组合键和鼠标侧键 1 / 2；修改立即生效。
- 区域截图左键拖动框选，右键取消。
- 截图历史、标注与自动保存等选项。

### AI 会话监测与悬浮球

- 读取本机 Codex、Claude Code 会话日志，显示累计 token、上下文已用量 / 容量、最近一轮用量、缓存命中率、输出速度和压缩次数。
- 上下文默认在 70% 起显示黄色、90% 起显示红色；缺失的数据保持未知，不作猜测。
- 小球默认直径 88，可调整为 72～112；左键点击展开所有已勾选指标，拖动移动，右键自定义内容和顺序。
- 按勾选顺序轮播，默认 5 秒，可设为 1～30 秒；展开详情时暂停轮播并继续更新数据。
- 可跟随主窗口选择、固定会话，或尝试匹配前台窗口；无法可靠匹配时提示选择。

日志中的 token 处理量不等于费用；输出速度、上下文容量及自动压缩次数仅在日志提供相应依据时显示。详细口径、数据源设置和使用说明见 [会话监测说明](DeskHider/SessionMonitoring/README.md)。

## 从源码构建

需要 Windows 与 [.NET 9 SDK](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)。在仓库根目录运行：

```powershell
dotnet build .\DeskHider\DeskHider.csproj -c Release
dotnet run --project .\SessionMonitor.Checks\SessionMonitor.Checks.csproj -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Publish.ps1
```

发布脚本生成 `release/Orbit.exe` 和 SHA256 校验文件。`SessionMonitor.Checks` 为控制台检查程序，覆盖日志解析、去重、缓存、压缩、阈值、文件增量读取、会话匹配、小球轮播及设置兼容。

## 目录

| 路径 | 内容 |
| --- | --- |
| `DeskHider/` | 应用源码；保留内部命名以兼容既有项目 |
| `DeskHider/SessionMonitoring/` | 会话数据解析、监测页面和悬浮球 |
| `DeskHider/Assets/` | 正式 SVG、PNG 和多尺寸 ICO 图标 |
| `DeskHider/tools/Generate-BrandAssets.ps1` | 图标生成脚本 |
| `SessionMonitor.Checks/` | 控制台自动检查 |
| `tools/Publish.ps1` | 本地打包脚本 |
| `release/` | 最终程序、校验值和简要运行说明 |

## 配置与本地数据

- 配置：`%AppData%\DeskHider\config.json`。
- 截图历史与日志继续使用原有本地目录；更名不迁移或清空用户数据。
- 会话监测读取本地 JSONL，不调用网络 API，不需要 API 密钥。
- 仓库只包含程序源码与发布文件，不包含个人配置、截图、会话日志或本地备份。

## 许可证

[MIT](LICENSE)。
