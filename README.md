# Win11 Taskbar Glass

一个基于 C# / .NET 8 WinForms 的 Windows 11 任务栏透明效果小工具。

## 功能
- 完全透明、模糊、亚克力效果
- 透明度滑块
- 系统托盘运行
- 开机启动开关
- 恢复默认效果

## 环境
- Windows 11
- .NET 8 SDK（开发/编译时需要）

## 编译运行
在项目目录打开 PowerShell 或终端：

```powershell
dotnet restore
dotnet run
```

生成单文件 EXE（Windows x64）：

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
```

EXE 位于：

`bin\Release\net8.0-windows\win-x64\publish\Win11TaskbarGlass.exe`

## 注意
- 本工具通过 Windows 非公开的 `SetWindowCompositionAttribute` 接口设置任务栏效果；不同 Windows 11 版本、主题和系统更新可能表现不同。
- 透明度滑块控制叠加色强度，实际视觉效果可能受系统主题、壁纸及任务栏状态影响。
- 如果效果没有及时刷新，可尝试重启 Windows 资源管理器或注销后重新登录。
- “恢复默认”会关闭本工具设置的任务栏效果。
