# 无需在自己电脑安装 .NET 的打包方式

当前 ChatGPT 执行环境没有 .NET SDK，无法在这里直接编译 EXE。项目已附带 GitHub Actions 自动打包配置。

1. 登录 GitHub，创建一个新的空仓库。
2. 将本项目全部文件上传到仓库（包括隐藏的 `.github` 文件夹）。
3. 打开仓库的 Actions 页面。
4. 选择 `Build Windows EXE` 工作流，点击 `Run workflow`（如果 push 到 main/master 也会自动运行）。
5. 等待运行成功，打开该次运行记录，在 Artifacts 区域下载 `Win11TaskbarGlass-Windows-x64`。
6. 解压后运行 `Win11TaskbarGlass.exe`。

GitHub 会使用 Windows 云端构建机和 .NET 8 SDK 编译，自己的电脑无需安装开发环境。
