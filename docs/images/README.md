# 界面素材说明

[返回项目首页](../../README.md)

## 图片列表

| 图片 | 内容 |
| --- | --- |
| [desktop-settings.png](desktop-settings.png) | 桌面设置和截图配置；演示使用 Alt + 侧键，非全新安装默认值 |
| [floating-ball.png](floating-ball.png) | 真实悬浮球和详情控件的组合说明图，外侧添加交互说明；球按 88px 绘制 |
| [ball-customization.png](ball-customization.png) | 自定义字段、顺序、外观、轮播及提醒设置 |
| [session-monitor.png](session-monitor.png) | 真实主窗口控件、合成的 Codex / Claude Code 会话与绿黄红示例 |

英文文档使用对应的 `.en.png` 图片，来自同一批合成数据与英文界面控件。

## 来源与隐私

- 对应应用版本：**1.2.3**。
- 这些是以生产 WinForms 控件离屏渲染的**界面演示图**，不是用户桌面实拍，也不是对真实使用过程的记录。
- 会话来自文档工具内固定合成的 `SessionSnapshot`，路径统一为 `C:\OrbitDemo`，会话名以 `demo-` 开头，模型名为 `demo-model`。
- 统计值只用于展示布局、格式和颜色，不代表任何真实模型的容量、性能、账单或使用量。
- 不上传真实会话日志、配置文件、截图历史或个人桌面。主窗口图只展示监测与桌面设置，不展示可能包含本机路径或窗口信息的诊断 / 历史 / 配置页面。
- 球图的各控件为了说明操作进行了排版组合；不是声称应用本身有一张同样布局的大页面。

## 重新生成

需要 Windows 和 .NET 10 SDK，在仓库根目录执行：

```powershell
dotnet run --project .\tools\Documentation.Capture\Documentation.Capture.csproj -c Release -- docs/images
dotnet run --project .\tools\Documentation.Capture\Documentation.Capture.csproj -c Release -- docs/images --english
```

工具仅用于文档，不随 `release/Orbit.exe` 自动运行，也不是应用中的新功能。它使用 UI-only 主窗体入口，不启动全局监听、开机自启、截图或壁纸修改；会话读取指向随机的不存在目录，小球不显示到桌面以避免启动前台窗口监测。构造主功能中心时仍可能读取未展示页面的本机历史 / 诊断元数据；这些控件不纳入图像，新增截图页面前需重新审查数据范围。

`DrawToBitmap` 的打印路径与实际屏幕绘制有所不同，工具使用应用自身的标签页绘制方法补全深色标签栏；系统原生控件主题、字体和 DPI 仍可能有差异。生成后应逐张目视检查，不能仅因工具返回成功就发布。

图片位于仓库内，首页以相对路径引用，无需第三方图床或外部徽章服务。图片与工具代码遵循仓库的 [MIT 许可证](../../LICENSE)。

## English

Chinese and English previews are rendered from the same production controls with fixed synthetic sessions. Files ending in `.en.png` use English UI labels. These are documentation illustrations, not captures of a user's desktop. Paths under `C:\OrbitDemo`, `demo-*` identifiers, and metric values are examples. No real conversations, account details, or screenshot history are included.

Use the commands above to regenerate each language. The renderer does not initialize production hooks, startup changes, or screen capture. Undisplayed history/diagnostic controls may still read local metadata during construction and must not be added to public illustrations without further isolation. Inspect all resulting images before publishing.
