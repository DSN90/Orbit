# Orbit · 星环

<img src="Orbit/Assets/Orbit.png" width="96" alt="Orbit 星环图标">

一款 Windows 桌面工具，集桌面整理、截图、窗口管理与 Codex / Claude Code 本地会话监测于一体。采用深蓝灰界面、冰蓝强调色与绿黄红状态提示，所有设置修改后自动生效。

## 下载与运行

1. 安装适用于 Windows x64 的 [.NET 10 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)（Desktop Runtime），保持运行时安全更新。
2. 下载 [最终版 Orbit.exe](https://gitee.com/dsn-kg/orbit/raw/main/release/Orbit.exe)，双击运行。
3. 双击系统托盘图标打开主窗口；右键托盘可显示会话悬浮球或退出。

支持 Windows 10 / 11 x64。发布文件为依赖 .NET 桌面运行时的单文件程序，不含运行时。更新程序前，请先从托盘退出正在运行的 Orbit。

可使用 `Get-FileHash .\release\Orbit.exe -Algorithm SHA256` 核对 [文件校验值](release/SHA256SUMS.txt)。

## 1.2.2 更新

- 修复反复切换中英文后，标题区 Logo 下移、被功能页遮挡的问题。约束标题区的内部行高，保持图标与应用名称居中；不同窗口宽度和布局缩放下均检查反复切换的位置稳定性。

## 1.2.1 更新

- 修复桌面中键隐藏图标时，动态壁纸消失并露出 Windows 静态壁纸的问题。现在只隐藏桌面图标列表，保留 Wallpaper Engine 等软件所在的桌面窗口；普通中键切换、壁纸模式和场景共用此修复。

## 1.2.0 使用要点

- **会话提醒**：显示悬浮球后，已监测的 Codex / Claude Code 主会话越过上下文黄线或红线、发生压缩，或日志明确记录本轮完成时，球上会短暂显示来源和事件。不会弹窗、发声或抢焦点。左键点球查看最近 8 条提醒及对应项目；右键 → 自定义可关闭提醒或修改默认 70% / 90% 阈值。初次读取和隐藏期间的历史不会补报，日志长时间不更新也不代表完成。
- **安静自启**：开启「开机自启」后，Windows 登录时只启动托盘和已设置显示的悬浮球，不打开主窗口。平时双击程序或托盘图标仍会打开主窗口；已有实例时不重复启动。旧版升级后手动运行新版一次，即可更新已启用的启动快捷方式。
- **壁纸模式**：在「桌面设置」开启「桌面中键切换」，再勾选「壁纸模式：同时隐藏会话悬浮球」。在桌面按中键进入，再按一次还原。任务栏由「同时隐藏 Windows 任务栏」决定，已开启 Windows 自动隐藏时不接管任务栏。原本隐藏的项目保持隐藏；正常退出 Orbit 也会解除临时隐藏。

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
- 新安装默认不保留截图历史、不自动保存图片；可在设置中主动开启。敏感区域请使用“隐私遮盖”，普通马赛克不保证不可识别。

### AI 会话监测与悬浮球

- 读取本机 Codex、Claude Code 会话日志，显示累计 token、上下文已用量 / 容量、最近一轮用量、缓存命中率、输出速度和压缩次数。
- 上下文默认在 70% 起显示黄色、90% 起显示红色；缺失的数据保持未知，不作猜测。
- 小球默认直径 88，可调整为 72～112；左键点击展开所有已勾选指标，拖动移动，右键自定义内容和顺序。
- 按勾选顺序轮播，默认 5 秒，可设为 1～30 秒；展开详情时暂停轮播并继续更新数据。
- 可跟随主窗口选择、固定会话，或尝试匹配前台窗口；无法可靠匹配时提示选择。

日志中的 token 处理量不等于费用；输出速度、上下文容量及自动压缩次数仅在日志提供相应依据时显示。详细口径、数据源设置和使用说明见 [会话监测说明](Orbit/SessionMonitoring/README.md)。

## 从源码构建

需要 Windows 与 [.NET 10 SDK](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)。在仓库根目录运行：

```powershell
dotnet build .\Orbit\Orbit.csproj -c Release
dotnet run --project .\SessionMonitor.Checks\SessionMonitor.Checks.csproj -c Release
dotnet run --project .\WindowsSecurity.Checks\WindowsSecurity.Checks.csproj -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Publish.ps1
```

发布脚本生成 `release/Orbit.exe` 和 SHA256 校验文件。`SessionMonitor.Checks` 为控制台检查程序，覆盖日志解析、去重、缓存、压缩、阈值、文件增量读取、会话匹配、小球轮播及设置兼容。

## 目录

| 路径 | 内容 |
| --- | --- |
| `Orbit/` | 应用源码 |
| `Orbit/SessionMonitoring/` | 会话数据解析、监测页面和悬浮球 |
| `Orbit/Assets/` | 正式 SVG、PNG 和多尺寸 ICO 图标 |
| `Orbit/tools/Generate-BrandAssets.ps1` | 图标生成脚本 |
| `SessionMonitor.Checks/` | 控制台自动检查 |
| `WindowsSecurity.Checks/` | Windows 快捷方式、图标路径、系统库加载和截图隐私检查 |
| `tools/Publish.ps1` | 本地打包脚本 |
| `release/` | 最终程序、校验值和简要运行说明 |

## 配置与本地数据

- 配置：`%AppData%\Orbit\config.json`。
- 截图历史：`%LocalAppData%\Orbit\Screenshots`；运行日志：`%LocalAppData%\Orbit\Orbit.log`。
- 截图历史与日志保存在本机，更新程序会保留用户数据。
- 会话监测读取本地 JSONL，不调用网络 API，不需要 API 密钥。
- 仓库只包含程序源码与发布文件，不包含个人配置、截图、会话日志或本地备份。

## 安全与隐私

程序按普通用户权限运行，不主动提权；无遥测、账户、云上传、远程控制或自动更新下载。快捷键功能使用全局键盘 / 鼠标钩子，截图及动态壁纸取色会读取对应屏幕像素。会话监测只读用户配置的本地目录，不读取网络共享或链接目录。截图放入系统剪贴板后，其他程序和 Windows 剪贴板历史 / 同步也可能读取它。

当前发布程序未做发布者代码签名，未经过独立安全审计；文件校验值用于核对下载是否一致，不能替代发布者签名或恶意软件检测。详细数据范围、默认设置、安全加固、验证结果及已知限制见 [安全与隐私说明](SECURITY.md)。

## 许可证

[MIT](LICENSE)。
