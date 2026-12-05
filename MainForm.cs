using Microsoft.Win32;
using System.Diagnostics;
using System.Drawing;
using System.Text.Json;

namespace Win11TaskbarGlass;

internal sealed class MainForm : Form
{
    private readonly ComboBox effectBox = new();
    private readonly TrackBar transparency = new();
    private readonly Label valueLabel = new();
    private readonly Label statusLabel = new();
    private readonly CheckBox startupBox = new();
    private readonly NotifyIcon tray = new();
    private readonly string appDir = AppContext.BaseDirectory;
    private readonly string logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Win11TaskbarGlass", "v4.log");
    private readonly string ttbPath;
    private bool closing;
    private bool initializing = true;
    private int requests;

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "Win11TaskbarGlassV4";

    public MainForm()
    {
        ttbPath = Path.Combine(appDir, "TranslucentTB.exe");
        Text = "Win11 Taskbar Glass V4";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 500);
        MinimumSize = new Size(500, 460);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(245, 247, 250);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(22), BackColor = BackColor };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        root.Controls.Add(new Label { Text = "Win11 Taskbar Glass", Font = new Font("Segoe UI Semibold", 19F), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        root.Controls.Add(new Label { Text = "V4 · Windows 11 XAML 任务栏适配引擎", ForeColor = Color.DimGray, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);

        var effectPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0, 5, 0, 0) };
        effectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); effectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        effectPanel.Controls.Add(MakeLabel("材质效果"), 0, 0);
        effectBox.DropDownStyle = ComboBoxStyle.DropDownList;
        effectBox.Items.AddRange(new object[] { "完全透明（Clear）", "模糊（Blur）", "亚克力（Acrylic）", "恢复 Windows 默认" });
        effectBox.SelectedIndex = 0; effectBox.Dock = DockStyle.Fill;
        effectPanel.Controls.Add(effectBox, 0, 1); root.Controls.Add(effectPanel, 0, 2);

        var opacityPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 5, 0, 0) };
        opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        opacityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); opacityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        opacityPanel.Controls.Add(MakeLabel("透明程度"), 0, 0);
        transparency.Minimum = 0; transparency.Maximum = 100; transparency.Value = 100; transparency.TickFrequency = 10; transparency.Dock = DockStyle.Fill;
        opacityPanel.Controls.Add(transparency, 0, 1);
        valueLabel.Text = "100%"; valueLabel.Dock = DockStyle.Fill; valueLabel.TextAlign = ContentAlignment.MiddleCenter; valueLabel.Font = new Font("Segoe UI Semibold", 10F);
        opacityPanel.Controls.Add(valueLabel, 1, 1); root.Controls.Add(opacityPanel, 0, 3);

        startupBox.Text = "开机时自动启动本程序"; startupBox.AutoSize = true; startupBox.Anchor = AnchorStyles.Left; startupBox.Checked = IsStartupEnabled(); root.Controls.Add(startupBox, 0, 4);

        var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 4, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); buttons.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        var apply = MakeButton("应用效果", true); var restore = MakeButton("恢复默认", false);
        var diagnose = MakeButton("引擎诊断", false); var openLog = MakeButton("打开日志", false);
        buttons.Controls.Add(apply, 0, 0); buttons.Controls.Add(restore, 1, 0); buttons.Controls.Add(diagnose, 0, 1); buttons.Controls.Add(openLog, 1, 1);
        root.Controls.Add(buttons, 0, 5);

        statusLabel.Text = "正在检查适配引擎…"; statusLabel.Dock = DockStyle.Fill; statusLabel.ForeColor = Color.FromArgb(65, 75, 85); statusLabel.Padding = new Padding(2, 8, 2, 0); statusLabel.AutoEllipsis = true;
        root.Controls.Add(statusLabel, 0, 6);

        effectBox.SelectedIndexChanged += (_, _) => { if (!initializing) ApplySettings("切换材质"); };
        transparency.ValueChanged += (_, _) => { valueLabel.Text = $"{transparency.Value}%"; if (!initializing) ApplySettings("调整透明程度"); };
        startupBox.CheckedChanged += (_, _) => SetStartup(startupBox.Checked);
        apply.Click += (_, _) => ApplySettings("点击应用按钮");
        restore.Click += (_, _) => { initializing = true; effectBox.SelectedIndex = 3; transparency.Value = 0; valueLabel.Text = "0%"; initializing = false; ApplySettings("点击恢复默认"); };
        diagnose.Click += (_, _) => ShowDiagnostics();
        openLog.Click += (_, _) => OpenLog();

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => ShowWindow());
        menu.Items.Add("恢复默认", null, (_, _) => { effectBox.SelectedIndex = 3; ApplySettings("托盘恢复默认"); });
        menu.Items.Add("引擎诊断", null, (_, _) => ShowDiagnostics());
        menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("退出", null, (_, _) => ExitApp());
        tray.Text = "Win11 Taskbar Glass V4"; tray.Icon = SystemIcons.Application; tray.ContextMenuStrip = menu; tray.Visible = true;
        tray.DoubleClick += (_, _) => ShowWindow();

        FormClosing += (_, e) => { if (!closing) { e.Cancel = true; Hide(); } };
        Shown += (_, _) => { initializing = false; StartEngineAndApply(); };
        WriteLog($"V4 启动。OS={Environment.OSVersion}; 64Bit={Environment.Is64BitOperatingSystem}; EngineExists={File.Exists(ttbPath)}");
    }

    private static Label MakeLabel(string value) => new() { Text = value, Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 10F), TextAlign = ContentAlignment.MiddleLeft };
    private static Button MakeButton(string value, bool primary) => new() { Text = value, Dock = DockStyle.Fill, Margin = new Padding(4), FlatStyle = primary ? FlatStyle.Flat : FlatStyle.Standard, BackColor = primary ? Color.FromArgb(30, 105, 210) : SystemColors.Control, ForeColor = primary ? Color.White : SystemColors.ControlText };

    private void StartEngineAndApply()
    {
        if (!File.Exists(ttbPath))
        {
            SetStatus("缺少 TranslucentTB 引擎文件。请使用 GitHub Actions 构建的完整 V4 压缩包。", false);
            WriteLog("启动失败：TranslucentTB.exe 不存在。");
            return;
        }
        try
        {
            if (!Process.GetProcessesByName("TranslucentTB").Any())
            {
                Process.Start(new ProcessStartInfo(ttbPath) { WorkingDirectory = appDir, UseShellExecute = true });
                WriteLog("已启动 TranslucentTB 引擎。");
            }
            else WriteLog("检测到 TranslucentTB 已在运行，复用现有进程。");
            ApplySettings("程序启动自动应用");
        }
        catch (Exception ex) { SetStatus("引擎启动失败：" + ex.Message, false); WriteLog("引擎启动异常：" + ex); }
    }

    private void ApplySettings(string source)
    {
        requests++;
        SetStatus($"第 {requests} 次请求：正在写入配置…", true);
        if (!File.Exists(ttbPath)) { SetStatus("未找到 TranslucentTB.exe，无法应用。", false); return; }
        try
        {
            string accent = effectBox.SelectedIndex switch { 0 => "clear", 1 => "blur", 2 => "acrylic", _ => "normal" };
            int alpha = effectBox.SelectedIndex == 3 ? 0 : (int)Math.Round((100 - transparency.Value) * 255.0 / 100.0);
            string color = $"#000000{alpha:X2}";
            var config = new
            {
                desktop_appearance = new { accent, color, show_peek = false, show_line = false, blur_radius = 12.0 },
                visible_window_appearance = new { enabled = false, accent, color, show_peek = false, show_line = false, blur_radius = 12.0 },
                maximized_window_appearance = new { enabled = false, accent, color, show_peek = false, show_line = false, blur_radius = 12.0 },
                start_opened_appearance = new { enabled = false, accent = "normal", color = "#00000000", show_peek = true, show_line = true },
                search_opened_appearance = new { enabled = false, accent = "normal", color = "#00000000", show_peek = true, show_line = true },
                task_view_opened_appearance = new { enabled = true, accent = "normal", color = "#00000000", show_peek = false, show_line = true },
                battery_saver_appearance = new { enabled = false, accent = "normal", color = "#00000000", show_peek = true, show_line = false },
                verbosity = "info"
            };
            string json = "// Generated by Win11 Taskbar Glass V4. Do not edit while this app is running.\n" + JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            string path = Path.Combine(appDir, "settings.json");
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, path, true);
            WriteLog($"请求 #{requests}；来源={source}；accent={accent}；color={color}；配置已写入 {path}");
            SetStatus($"第 {requests} 次：配置已写入，TranslucentTB 将自动重新加载。效果={accent}，透明程度={transparency.Value}%", true);
            if (!Process.GetProcessesByName("TranslucentTB").Any())
                Process.Start(new ProcessStartInfo(ttbPath) { WorkingDirectory = appDir, UseShellExecute = true });
        }
        catch (Exception ex) { SetStatus("应用失败：" + ex.Message, false); WriteLog("应用异常：" + ex); }
    }

    private void ShowDiagnostics()
    {
        var lines = new List<string>
        {
            "Win11 Taskbar Glass V4 诊断信息", "================================",
            $"系统：{Environment.OSVersion}", $"系统架构：{(Environment.Is64BitOperatingSystem ? "x64" : "x86")}",
            $"本程序目录：{appDir}", $"TranslucentTB.exe：{(File.Exists(ttbPath) ? "存在" : "不存在")}",
            $"TranslucentTB 进程：{(Process.GetProcessesByName("TranslucentTB").Any() ? "运行中" : "未运行")}",
            $"配置文件：{Path.Combine(appDir, "settings.json")}", $"配置文件存在：{File.Exists(Path.Combine(appDir, "settings.json"))}",
            $"本程序日志：{logPath}", "", "注意：V4 不再直接调用 SetWindowCompositionAttribute。",
            "Windows 11 XAML 任务栏的实际背景修改由 TranslucentTB 的 ExplorerTAP/XAML Diagnostics 引擎完成。"
        };
        using var dialog = new Form { Text = "V4 引擎诊断", StartPosition = FormStartPosition.CenterParent, Size = new Size(680, 430), MinimumSize = new Size(520, 350) };
        dialog.Controls.Add(new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Text = string.Join(Environment.NewLine, lines) });
        dialog.ShowDialog(this);
        WriteLog("用户打开引擎诊断。");
    }

    private void SetStatus(string text, bool ok)
    {
        statusLabel.Text = text;
        statusLabel.ForeColor = ok ? Color.FromArgb(25, 115, 65) : Color.Firebrick;
        statusLabel.Refresh();
    }

    private void WriteLog(string message)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(logPath)!); File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}"); } catch { }
    }

    private void OpenLog()
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(logPath)!); if (!File.Exists(logPath)) File.WriteAllText(logPath, ""); Process.Start(new ProcessStartInfo(logPath) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "无法打开日志"); }
    }

    private static bool IsStartupEnabled() { using var key = Registry.CurrentUser.OpenSubKey(RunKey); return key?.GetValue(AppName) is string; }
    private void SetStartup(bool enabled)
    {
        try { using var key = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey); if (enabled) key.SetValue(AppName, $"\"{Application.ExecutablePath}\""); else key.DeleteValue(AppName, false); }
        catch (Exception ex) { MessageBox.Show("设置开机启动失败：" + ex.Message); }
    }
    private void ShowWindow() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    private void ExitApp()
    {
        var result = MessageBox.Show("退出控制程序前，将任务栏恢复为 Windows 默认样式。是否继续？", "退出 V4", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;
        effectBox.SelectedIndex = 3; ApplySettings("退出程序恢复默认");
        closing = true; tray.Visible = false; Close();
    }
    protected override void Dispose(bool disposing) { if (disposing) tray.Dispose(); base.Dispose(disposing); }
}
