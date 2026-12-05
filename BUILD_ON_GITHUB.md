# GitHub Actions 编译步骤

1. 打开你的 GitHub 仓库。
2. 进入 `Add file` -> `Upload files`。
3. 上传本项目文件，并覆盖仓库中同名的 V2 文件；确保 `.github/workflows/build.yml` 也一并更新。
4. 点击 `Commit changes`。
5. 打开仓库顶部的 `Actions`，进入 `Build Windows EXE`。
6. 等待工作流显示绿色成功标记。
7. 在本次运行页面底部的 Artifacts 中下载 `Win11TaskbarGlass-V3-Windows-x64`。
8. 解压 ZIP，运行 `Win11TaskbarGlass.exe`。

本项目使用 .NET 8 自包含发布，目标为 Windows x64，不需要另外安装 .NET Runtime。
