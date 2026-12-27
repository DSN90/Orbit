# 贡献指南

[English](CONTRIBUTING.en.md)

[返回首页](README.md) · [常见问题](docs/FAQ.md) · [安全说明](SECURITY.md)

欢迎修复兼容问题、改善界面、补充脱敏测试样例或完善说明。请优先保持程序轻量、按普通用户权限运行，以及本地只读会话监测的边界。

## 提交问题时需要的信息

请在 [GitHub Issues](https://github.com/DSN90/Orbit/issues) 或 [Gitee Issues](https://gitee.com/dsn-kg/orbit/issues) 使用下面的结构：

```text
Orbit 版本：
Windows 版本 / 架构：
显示器数量与缩放：
问题所在页面或功能：
复现步骤：
期望结果：
实际结果：
是否能稳定复现：
已尝试的排查方式：
```

- 鼠标问题：补充侧键录制结果、驱动是否重映射、截图组合设置。
- 壁纸问题：补充壁纸软件 / 版本、是否壁纸模式、任务栏自动隐藏状态。
- 会话问题：补充工具名称、日志大小、读取错误或缺失字段；不要直接提交整份真实日志。
- 界面问题：补充窗口尺寸、系统缩放与语言；截图先隐藏个人路径、会话内容和账号。

**不要在公开 Issue、代码或测试数据里提交密钥、令牌、账户文件、完整对话、私人截图或本机配置。** 若涉及敏感安全问题，不要先公开可用于攻击的信息；请优先通过仓库维护者已公开的联系渠道沟通。仓库未承诺专用安全邮箱或响应时限。

## 开发环境

- Windows x64。
- .NET 10 SDK。
- Git（仅在需要克隆 / 提交时）。

在仓库根目录：

```powershell
dotnet build .\Orbit\Orbit.csproj -c Release
dotnet run --project .\SessionMonitor.Checks\SessionMonitor.Checks.csproj -c Release
dotnet run --project .\WindowsSecurity.Checks\WindowsSecurity.Checks.csproj -c Release
```

Windows 检查包含布局与消息线程测试，可能创建测试窗体；它不安装生产全局钩子、不注入用户输入、不保存用户设置。部分权限相关用例会明确跳过，不应把“跳过”改写成“已验证”。

## 修改原则

1. **控制范围**：一次提交聚焦一个问题，说明原因、改动与验证结果。
2. **保持数据真实**：日志缺字段时显示未知；不推测费用、上下文容量、自动压缩触发类型或本轮完成。
3. **保护输入响应**：低级钩子保持短小，不在回调中做界面刷新、截图、磁盘读取或同步等待界面。
4. **尊重本地设置**：不要默认启用截图留存，不主动修改系统权限或安全设置。
5. **保留原有状态**：桌面、任务栏和窗口操作考虑退出还原，不扩大到无关窗口。
6. **新增回归检查**：优先使用合成日志与临时目录，不依赖开发者个人会话。
7. **文档跟随实现**：中英文 UI、默认值、FAQ 和使用说明保持一致；不要将计划中的能力写成已支持。

## 打包

先退出运行中的旧版，再执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Publish.ps1
```

脚本更新 `release/Orbit.exe` 和 `release/SHA256SUMS.txt`。当前为 Windows x64、依赖 .NET Desktop Runtime 的单文件发布。只有文档改动时不必重打包 EXE，也不要为文档提交修改现有校验值。

## 更新演示图

```powershell
dotnet run --project .\tools\Documentation.Capture\Documentation.Capture.csproj -c Release -- docs/images
```

工具使用生产控件和固定合成会话生成图像，不调用生产主窗体的服务初始化、不安装输入钩子、不截图桌面、不修改用户设置。构造功能中心时，未展示的历史 / 诊断控件可能读取本地元数据；**不要增加这些页面的公开截图，除非先实现完整的数据隔离并审查输出**。

所有图片必须逐张检查：不出现用户名、个人路径、真实聊天、账号或密钥；正文明确标记演示数据。系统主题和字体可能影响生成结果，不以逐像素一致作为兼容标准。详见 [图片说明](docs/images/README.md)。

## 提交前清单

- [ ] 构建通过，相关检查已运行，跳过 / 未验证项如实说明。
- [ ] 没有把个人配置、日志、截图历史、备份或构建缓存纳入提交。
- [ ] 文档链接、图片路径、默认设置与程序行为一致。
- [ ] 没有改变会话只读、无后台上传、默认不留存截图等隐私边界。
- [ ] 若发布 EXE，已验证版本与 SHA256；仅文档更新则未改动程序。

贡献内容适用仓库 [MIT 许可证](LICENSE)。
