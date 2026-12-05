# Win11 Taskbar Glass V4

针对 Windows 11 22H2/23H2/24H2 XAML 任务栏重新设计的控制界面。

## 核心变化

V3 直接对 `Shell_TrayWnd` 调用 `SetWindowCompositionAttribute`。在 Windows 11 22H2 及更新版本，任务栏背景由 XAML 绘制，旧窗口属性 API 返回成功并不代表视觉效果会变化。

V4 不再自行重复调用旧 API，而是将官方 TranslucentTB portable x64 作为任务栏渲染引擎。V4 控制界面生成引擎支持的 `settings.json`，引擎监视配置文件并通过 ExplorerTAP / XAML Diagnostics 修改 XAML 任务栏背景画刷。

## GitHub Actions 构建

将本项目所有文件上传到仓库根目录，覆盖旧版本对应文件。提交后进入 Actions，下载 `Win11TaskbarGlass-V4-Windows-x64` Artifact。该 Artifact 是完整运行包，不是单独一个 EXE：必须保留 TranslucentTB.exe、Xaml.dll、ExplorerTAP.dll、ExplorerHooks.dll、ProgramLog.dll、resources.pri、Assets 和配置文件在同一目录。

## 运行

双击 `Win11TaskbarGlass.exe`。首次启动时自动启动同目录的 TranslucentTB 引擎。透明程度 100% 表示完全透明；0% 表示不透明。配置文件由 V4 写入同目录 `settings.json`，TranslucentTB 会监视并自动重新加载。

## 运行要求与限制

- Windows 11 x64。
- 官方 portable 引擎需要 Visual C++ 2015–2022 Redistributable、Microsoft.VCLibs.140.00 和 Microsoft.UI.Xaml.2.8；缺少框架时引擎可能无法启动。Windows 11 常见环境通常已具备，但 LTSC 镜像可能精简过组件。
- Windows 更新可能改变任务栏 XAML 结构，XAML Diagnostics 也可能初始化超时；因此不能保证每个 LTSC 镜像/补丁组合都兼容。
- 退出 V4 控制程序会写入恢复默认配置；TranslucentTB 引擎本身仍留在系统托盘运行，可从其托盘菜单退出。

## 第三方组件

任务栏实际 XAML 渲染由 TranslucentTB 项目提供，采用 GPL-3.0 许可证。其源代码及许可证：https://github.com/TranslucentTB/TranslucentTB 。构建工作流从官方 GitHub Releases 获取最新 portable x64 ZIP，并随完整 Artifact 一并提供许可证文本。
