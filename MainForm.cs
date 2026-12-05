using Microsoft.Win32;
using System;
using System.Drawing;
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
    private bool reallyExit;
    private bool initializing = true;

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "Win11TaskbarGlass";

    public MainForm()
    {
        Text = "Win11 Taskbar Glass V2";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(470, 470);
        ClientSize = new Size(540, 510);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(245, 247, 250);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(22),
            BackColor = BackColor,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var title = new Label
        {
            Text = "Win11 Taskbar Glass",
            Font = new Font("Segoe UI Semibold", 18F),
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(title, 0, 0);

        var subtitle = new Label
        {
            Text = "V2 · 适配高 DPI 显示，并提供任务栏效果诊断",
            ForeColor = Color.DimGray,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(subtitle, 0, 1);

        var effectPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
        effectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        effectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        effectPanel.Controls.Add(MakeLabel("材质效果"), 0, 0);
        effectBox.DropDownStyle = ComboBoxStyle.DropDownList;
        effectBox.Items.AddRange(new object[] { "完全透明", "模糊", "亚克力" });
        effectBox.SelectedIndex = 0;
        effectBox.Dock = DockStyle.Fill;
        effectPanel.Controls.Add(effectBox, 0, 1);
        root.Controls.Add(effectPanel, 0, 2);

        var opacityPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
        opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        opacityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        opacityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        opacityPanel.Controls.Add(MakeLabel("透明度"), 0, 0);
        transparency.Minimum = 0;
        transparency.Maximum = 100;
        transparency.Value = 75;
        transparency.TickFrequency = 10;
        transparency.SmallChange = 5;
        transparency.LargeChange = 10;
        transparency.Dock = DockStyle.Fill;
        opacityPanel.Controls.Add(transparency, 0, 1);
        valueLabel.Text = "75%";
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.TextAlign = ContentAlignment.MiddleCenter;
        valueLabel.Font = new Font("Segoe UI Semibold", 10F);
        opacityPanel.Controls.Add(valueLabel, 1, 1);
        root.Controls.Add(opacityPanel, 0, 3);

        startupBox.Text = "开机时自动启动";
        startupBox.AutoSize = true;
        startupBox.Anchor = AnchorStyles.Left;
        startupBox.Checked = IsStartupEnabled();
        root.Controls.Add(startupBox, 0, 4);

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 6, 0, 0) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var resetButton = new Button { Text = "恢复默认", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 8) };
        var applyButton = new Button { Text = "应用效果", Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 105, 210), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(8, 0, 0, 8) };
        applyButton.FlatAppearance.BorderSize = 0;
        bottom.Controls.Add(resetButton, 0, 0);
        bottom.Controls.Add(applyButton, 1, 0);
        statusLabel.Text = "正在初始化…";
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.AutoEllipsis = true;
        statusLabel.ForeColor = Color.FromArgb(70, 80, 90);
        statusLabel.Padding = new Padding(2, 8, 2, 0);
        bottom.Controls.Add(statusLabel, 0, 1);
        bottom.SetColumnSpan(statusLabel, 2);
        root.Controls.Add(bottom, 0, 5);

        effectBox.SelectedIndexChanged += (_, _) => { if (!initializing) ApplyEffect(); };
        transparency.ValueChanged += (_, _) =>
        {
            valueLabel.Text = $"{transparency.Value}%";
            if (!initializing) ApplyEffect();
        };
        startupBox.CheckedChanged += (_, _) => SetStartup(startupBox.Checked);
        applyButton.Click += (_, _) => ApplyEffect();
        resetButton.Click += (_, _) =>
        {
            initializing = true;
            effectBox.SelectedIndex = 0;
            transparency.Value = 0;
            valueLabel.Text = "0%";
            initializing = false;
            var result = TaskbarEffects.Apply(TaskbarEffect.Normal, 0);
            ShowResult(result, "已请求恢复 Windows 默认任务栏效果");
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => ShowWindow());
        menu.Items.Add("恢复默认", null, (_, _) =>
        {
            var result = TaskbarEffects.Apply(TaskbarEffect.Normal, 0);
            ShowResult(result, "已请求恢复默认效果");
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitApplication());
        trayIcon.Text = "Win11 Taskbar Glass V2";
        trayIcon.Icon = SystemIcons.Application;
        trayIcon.ContextMenuStrip = menu;
        trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, _) => ShowWindow();

        FormClosing += (_, e) =>
        {
            if (!reallyExit) { e.Cancel = true; Hide(); }
        };
        Shown += (_, _) =>
        {
            initializing = false;
            ApplyEffect();
        };
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        AutoSize = false,
        Font = new Font("Segoe UI Semibold", 10F),
        TextAlign = ContentAlignment.MiddleLeft
    };

    private void ApplyEffect()
    {
        var effect = effectBox.SelectedIndex switch
        {
            0 => TaskbarEffect.Transparent,
            1 => TaskbarEffect.Blur,
            2 => TaskbarEffect.Acrylic,
            _ => TaskbarEffect.Transparent
        };
        var result = TaskbarEffects.Apply(effect, transparency.Value);
        ShowResult(result, result.Success ? "效果已提交" : "效果应用失败");
    }

    private void ShowResult(TaskbarApplyResult result, string prefix)
    {
        var detail = result.Success
            ? $"{prefix}（{result.TargetCount} 个任务栏窗口）"
            : $"{prefix}：{result.Message}";
        statusLabel.Text = detail;
        statusLabel.ForeColor = result.Success ? Color.FromArgb(25, 115, 65) : Color.FromArgb(180, 55, 45);
        Text = result.Success ? "Win11 Taskbar Glass V2" : "Win11 Taskbar Glass V2 - 应用失败";
    }

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
        return key?.GetValue(AppName) is string;
    }

    private static void SetStartup(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) key.SetValue(AppName, $"\"{Application.ExecutablePath}\"");
            else key.DeleteValue(AppName, false);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"设置开机启动失败：{ex.Message}", "Win11 Taskbar Glass", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        reallyExit = true;
        trayIcon.Visible = false;
        TaskbarEffects.Apply(TaskbarEffect.Normal, 0);
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) trayIcon.Dispose();
        base.Dispose(disposing);
    }
}
