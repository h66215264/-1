using Microsoft.Win32;
using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Win11TaskbarGlass;

internal sealed class MainForm : Form
{
    private readonly ComboBox effectBox = new();
    private readonly TrackBar transparency = new();
    private readonly Label valueLabel = new();
    private readonly Label statusLabel = new();
    private readonly CheckBox startupBox = new();
    private readonly NotifyIcon trayIcon = new();
    private readonly string logPath;
    private bool reallyExit;
    private bool initializing = true;
    private int applyCount;

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "Win11TaskbarGlass";

    public MainForm()
    {
        logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Win11TaskbarGlass", "diagnostic.log");
        Text = "Win11 Taskbar Glass V3";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(480, 510);
        ClientSize = new Size(560, 570);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(245, 247, 250);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(22), BackColor = BackColor };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        root.Controls.Add(new Label { Text = "Win11 Taskbar Glass", Font = new Font("Segoe UI Semibold", 18F), AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        root.Controls.Add(new Label { Text = "V3 · 点击反馈、运行日志、任务栏窗口诊断", ForeColor = Color.DimGray, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);

        var effectPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
        effectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); effectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        effectPanel.Controls.Add(MakeLabel("材质效果"), 0, 0);
        effectBox.DropDownStyle = ComboBoxStyle.DropDownList; effectBox.Items.AddRange(new object[] { "完全透明", "模糊", "亚克力" }); effectBox.SelectedIndex = 0; effectBox.Dock = DockStyle.Fill;
        effectPanel.Controls.Add(effectBox, 0, 1); root.Controls.Add(effectPanel, 0, 2);

        var opacityPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
        opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        opacityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); opacityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        opacityPanel.Controls.Add(MakeLabel("透明度"), 0, 0);
        transparency.Minimum = 0; transparency.Maximum = 100; transparency.Value = 75; transparency.TickFrequency = 10; transparency.SmallChange = 5; transparency.LargeChange = 10; transparency.Dock = DockStyle.Fill;
        opacityPanel.Controls.Add(transparency, 0, 1);
        valueLabel.Text = "75%"; valueLabel.Dock = DockStyle.Fill; valueLabel.TextAlign = ContentAlignment.MiddleCenter; valueLabel.Font = new Font("Segoe UI Semibold", 10F); opacityPanel.Controls.Add(valueLabel, 1, 1);
        root.Controls.Add(opacityPanel, 0, 3);

        startupBox.Text = "开机时自动启动"; startupBox.AutoSize = true; startupBox.Anchor = AnchorStyles.Left; startupBox.Checked = IsStartupEnabled(); root.Controls.Add(startupBox, 0, 4);

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(0, 6, 0, 0) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var resetButton = new Button { Text = "恢复默认", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 8) };
        var applyButton = new Button { Text = "应用效果", Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 105, 210), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(8, 0, 0, 8) };
        applyButton.FlatAppearance.BorderSize = 0;
        var diagnosticButton = new Button { Text = "打开诊断信息", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 8) };
        var logButton = new Button { Text = "打开日志文件", Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 8) };
        bottom.Controls.Add(resetButton, 0, 0); bottom.Controls.Add(applyButton, 1, 0);
        bottom.Controls.Add(diagnosticButton, 0, 1); bottom.Controls.Add(logButton, 1, 1);
        statusLabel.Text = "正在初始化…"; statusLabel.Dock = DockStyle.Fill; statusLabel.AutoEllipsis = true; statusLabel.ForeColor = Color.FromArgb(70, 80, 90); statusLabel.Padding = new Padding(2, 8, 2, 0);
        bottom.Controls.Add(statusLabel, 0, 2); bottom.SetColumnSpan(statusLabel, 2); root.Controls.Add(bottom, 0, 5);

        effectBox.SelectedIndexChanged += (_, _) => { if (!initializing) ApplyEffect("切换材质"); };
        transparency.ValueChanged += (_, _) => { valueLabel.Text = $"{transparency.Value}%"; if (!initializing) ApplyEffect("调整透明度"); };
        startupBox.CheckedChanged += (_, _) => SetStartup(startupBox.Checked);
        applyButton.Click += (_, _) => ApplyEffect("点击应用按钮");
        resetButton.Click += (_, _) =>
        {
            initializing = true; effectBox.SelectedIndex = 0; transparency.Value = 0; valueLabel.Text = "0%"; initializing = false;
            ApplySpecific(TaskbarEffect.Normal, 0, "点击恢复默认按钮");
        };
        diagnosticButton.Click += (_, _) => ShowDiagnostics();
        logButton.Click += (_, _) => OpenLog();

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => ShowWindow());
        menu.Items.Add("打开诊断信息", null, (_, _) => ShowDiagnostics());
        menu.Items.Add("恢复默认", null, (_, _) => ApplySpecific(TaskbarEffect.Normal, 0, "托盘菜单恢复默认"));
        menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("退出", null, (_, _) => ExitApplication());
        trayIcon.Text = "Win11 Taskbar Glass V3"; trayIcon.Icon = SystemIcons.Application; trayIcon.ContextMenuStrip = menu; trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, _) => ShowWindow();

        FormClosing += (_, e) => { if (!reallyExit) { e.Cancel = true; Hide(); } };
        Shown += (_, _) => { initializing = false; WriteLog("程序启动；开始执行首次效果应用。"); ApplyEffect("程序启动自动应用"); };
        WriteLog($"程序初始化。OS={Environment.OSVersion}; 64BitOS={Environment.Is64BitOperatingSystem}; 64BitProcess={Environment.Is64BitProcess}");
    }

    private static Label MakeLabel(string text) => new() { Text = text, Dock = DockStyle.Fill, AutoSize = false, Font = new Font("Segoe UI Semibold", 10F), TextAlign = ContentAlignment.MiddleLeft };

    private void ApplyEffect(string source)
    {
        var effect = effectBox.SelectedIndex switch { 0 => TaskbarEffect.Transparent, 1 => TaskbarEffect.Blur, 2 => TaskbarEffect.Acrylic, _ => TaskbarEffect.Transparent };
        ApplySpecific(effect, transparency.Value, source);
    }

    private void ApplySpecific(TaskbarEffect effect, int opacity, string source)
    {
        applyCount++;
        statusLabel.ForeColor = Color.DarkOrange;
        statusLabel.Text = $"已触发第 {applyCount} 次应用请求，正在调用 Windows 接口…";
        statusLabel.Refresh(); Application.DoEvents();
        WriteLog($"第 {applyCount} 次请求开始：来源={source}；效果={effect}；透明度={opacity}%");
        var result = TaskbarEffects.Apply(effect, opacity);
        var summary = result.Success ? "API 调用已返回成功" : "API 调用失败";
        statusLabel.Text = $"第 {applyCount} 次：{summary}；目标 {result.TargetCount}，成功 {result.SucceededCount}，失败 {result.FailedCount}。{result.Message}";
        statusLabel.ForeColor = result.Success ? Color.FromArgb(25, 115, 65) : Color.FromArgb(180, 55, 45);
        Text = result.Success ? "Win11 Taskbar Glass V3" : "Win11 Taskbar Glass V3 - 应用失败";
        WriteLog($"第 {applyCount} 次请求结束：{summary}；{result.Message}{Environment.NewLine}{result.Details}");
    }

    private void ShowDiagnostics()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Win11 Taskbar Glass V3 诊断信息"); sb.AppendLine("================================");
        sb.AppendLine($"系统版本：{Environment.OSVersion}"); sb.AppendLine($"64 位系统：{Environment.Is64BitOperatingSystem}"); sb.AppendLine($"64 位进程：{Environment.Is64BitProcess}");
        sb.AppendLine($"进程 DPI：{DeviceDpi}"); sb.AppendLine($"日志路径：{logPath}"); sb.AppendLine(); sb.AppendLine("检测到的任务栏窗口：");
        try
        {
            var windows = TaskbarEffects.FindTaskbarWindows();
            if (windows.Count == 0) sb.AppendLine("未检测到任务栏窗口。");
            foreach (var w in windows) sb.AppendLine($"{w.Name} | {w.ClassName} | HWND=0x{w.Handle.ToInt64():X}");
        }
        catch (Exception ex) { sb.AppendLine("枚举失败：" + ex); }
        sb.AppendLine(); sb.AppendLine("说明：API 调用成功只代表系统接口接受了请求，不保证任务栏一定呈现预期材质。");
        using var form = new Form { Text = "诊断信息", StartPosition = FormStartPosition.CenterParent, Size = new Size(650, 480), MinimumSize = new Size(500, 350), Font = Font };
        var text = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Text = sb.ToString() };
        form.Controls.Add(text); form.ShowDialog(this);
        WriteLog("用户打开诊断信息窗口。");
    }

    private void OpenLog()
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(logPath)!); if (!File.Exists(logPath)) File.WriteAllText(logPath, ""); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(logPath) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show($"无法打开日志：{ex.Message}\n日志路径：{logPath}", "打开日志失败", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void WriteLog(string message)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(logPath)!); File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}", Encoding.UTF8); }
        catch { /* 日志写入失败不应阻断主界面 */ }
    }

    private static bool IsStartupEnabled() { using var key = Registry.CurrentUser.OpenSubKey(RunKey, false); return key?.GetValue(AppName) is string; }
    private static void SetStartup(bool enabled)
    {
        try { using var key = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey); if (enabled) key.SetValue(AppName, $"\"{Application.ExecutablePath}\""); else key.DeleteValue(AppName, false); }
        catch (Exception ex) { MessageBox.Show($"设置开机启动失败：{ex.Message}", "Win11 Taskbar Glass", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
    private void ShowWindow() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    private void ExitApplication() { reallyExit = true; trayIcon.Visible = false; ApplySpecific(TaskbarEffect.Normal, 0, "退出程序恢复默认"); Close(); }
    protected override void Dispose(bool disposing) { if (disposing) trayIcon.Dispose(); base.Dispose(disposing); }
}
