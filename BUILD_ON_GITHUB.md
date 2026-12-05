# GitHub 网页上传与编译

1. 下载并解压 V4 源码 ZIP。
2. 打开自己的 GitHub 仓库，进入 Add file -> Upload files。
3. 上传解压后的项目内容，保持 `.github/workflows/build.yml` 路径正确，覆盖旧版同名文件。
4. 点击 Commit changes。
5. 打开 Actions，等待 Build Windows EXE 绿色成功。
6. 进入成功的运行记录，在 Artifacts 下载 `Win11TaskbarGlass-V4-Windows-x64`。
7. 解压完整 Artifact，双击 `Win11TaskbarGlass.exe`。不要只复制 EXE，必须保留同目录引擎文件和 Assets 文件夹。

如果引擎未启动，先检查是否安装 Microsoft Visual C++ 2015-2022 Redistributable、Microsoft.VCLibs.140.00 和 Microsoft.UI.Xaml.2.8。
