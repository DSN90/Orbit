# Orbit · 星环（Windows x64）

安装最新受支持的 .NET 10 Desktop Runtime（Windows x64）后运行 `Orbit.exe`。本程序不包含运行时，也不自动安装运行时。

新用户可先看 [带界面图的项目首页](../README.md)、[快速上手](../docs/GETTING_STARTED.md) 与 [常见问题](../docs/FAQ.md)。仓库同时提供可运行程序和 MIT 开源代码。

详细操作请看 [完整功能与菜单手册](../docs/USER_GUIDE.md) 和 [快捷键设置指南](../docs/HOTKEYS.md)。全新安装默认 **Tab + 侧键1 全屏截图、Tab + 侧键2 区域截图**；升级保留原配置，演示图中的 Alt 组合不是默认值。

1.2.3：修复会话监测刷新时鼠标间歇卡顿；输入监听独立处理，列表只更新变化数据，隐藏监测页后暂停轮询。保留原有截图侧键与动态壁纸兼容修复。

1.2.2：修复反复切换中英文后 Logo 下移、被遮挡的问题，保留 1.2.1 的动态壁纸兼容修复。

1.2.0：开启自启后登录时不弹主窗口；双击程序或托盘图标可打开主窗口；右键托盘可显示悬浮球或退出。更新程序前，请先退出正在运行的 Orbit。更新后设置继续保留；请手动运行一次新版以刷新已启用的启动快捷方式。

`SHA256SUMS.txt` 为当前程序的 SHA256 校验值。源码、功能说明及重新打包方法见 [仓库说明](../README.md)。

程序未做发布者代码签名。安全行为、验证范围及限制见 [安全与隐私说明](../SECURITY.md)。

## English

Run `Orbit.exe` on Windows 10 / 11 x64 with .NET 10 Desktop Runtime installed. The single-file distribution does not bundle the runtime. The executable is not publisher-signed; verify its SHA256 using `SHA256SUMS.txt` and review [security information](../SECURITY.en.md).

New installations use **Tab + Side 1** for full capture and **Tab + Side 2** for region capture. Existing configuration is retained on updates. Exit the old instance through the tray before replacing the executable.

Documentation: [English overview](../README.en.md), [user guide](../docs/USER_GUIDE.en.md), and [hotkey reference](../docs/HOTKEYS.en.md). Source and distribution are hosted on [GitHub](https://github.com/DSN90/Orbit) and [Gitee](https://gitee.com/dsn-kg/orbit); synchronization is maintained manually.
