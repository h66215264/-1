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
    private readonly CheckBox startupBox = new();
    private readonly NotifyIcon trayIcon = new();
    private bool reallyExit;

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "Win11TaskbarGlass";

    public MainForm()
    {
        Text = "Win11 Taskbar Glass";
        ClientSize = new Size(420, 340);
        MinimumSize = new Size(420, 340);
        MaximumSize = new Size(420, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(245, 247, 250);

        var title = new Label
        {
            Text = "Win11 Taskbar Glass",
            Font = new Font("Segoe UI Semibold", 17F),
            AutoSize = true,
            Location = new Point(24, 20)
        };
        Controls.Add(title);

        var subtitle = new Label
        {
            Text = "调整 Windows 11 任务栏的透明与材质效果",
            ForeColor = Color.DimGray,
            AutoSize = true,
            Location = new Point(26, 55)
        };
        Controls.Add(subtitle);

        Controls.Add(MakeLabel("透明效果", 26, 100));
        effectBox.DropDownStyle = ComboBoxStyle.DropDownList;
        effectBox.Items.AddRange(new object[] { "完全透明", "模糊", "亚克力" });
        effectBox.SelectedIndex = 0;
        effectBox.Location = new Point(26, 126);
        effectBox.Width = 350;
        effectBox.SelectedIndexChanged += (_, _) => ApplyEffect();
        Controls.Add(effectBox);

        Controls.Add(MakeLabel("透明度", 26, 174));
        transparency.Minimum = 0;
        transparency.Maximum = 100;
        transparency.Value = 75;
        transparency.TickFrequency = 10;
        transparency.SmallChange = 5;
        transparency.LargeChange = 10;
        transparency.Location = new Point(20, 198);
        transparency.Width = 310;
        transparency.ValueChanged += (_, _) =>
        {
            valueLabel.Text = $"{transparency.Value}%";
            ApplyEffect();
        };
        Controls.Add(transparency);

        valueLabel.Text = "75%";
        valueLabel.Location = new Point(340, 207);
        valueLabel.AutoSize = true;
        valueLabel.Font = new Font("Segoe UI Semibold", 10F);
        Controls.Add(valueLabel);

        startupBox.Text = "开机时自动启动";
        startupBox.AutoSize = true;
        startupBox.Location = new Point(26, 252);
        startupBox.Checked = IsStartupEnabled();
        startupBox.CheckedChanged += (_, _) => SetStartup(startupBox.Checked);
        Controls.Add(startupBox);

        var resetButton = new Button
        {
            Text = "恢复默认",
            Location = new Point(26, 286),
            Size = new Size(105, 32)
        };
        resetButton.Click += (_, _) =>
        {
            effectBox.SelectedIndex = 0;
            transparency.Value = 0;
            TaskbarEffects.Apply(TaskbarEffect.Normal, 0);
        };
        Controls.Add(resetButton);

        var applyButton = new Button
        {
            Text = "应用效果",
            Location = new Point(271, 286),
            Size = new Size(105, 32),
            BackColor = Color.FromArgb(30, 105, 210),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        applyButton.FlatAppearance.BorderSize = 0;
        applyButton.Click += (_, _) => ApplyEffect();
        Controls.Add(applyButton);

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => ShowWindow());
        menu.Items.Add("恢复默认", null, (_, _) => TaskbarEffects.Apply(TaskbarEffect.Normal, 0));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitApplication());

        trayIcon.Text = "Win11 Taskbar Glass";
        trayIcon.Icon = SystemIcons.Application;
        trayIcon.ContextMenuStrip = menu;
        trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, _) => ShowWindow();

        FormClosing += (_, e) =>
        {
            if (!reallyExit)
            {
                e.Cancel = true;
                Hide();
            }
        };

        Shown += (_, _) => ApplyEffect();
    }

    private static Label MakeLabel(string text, int x, int y) =>
        new() { Text = text, Location = new Point(x, y), AutoSize = true,
                Font = new Font("Segoe UI Semibold", 10F) };

    private void ApplyEffect()
    {
        var effect = effectBox.SelectedIndex switch
        {
            0 => TaskbarEffect.Transparent,
            1 => TaskbarEffect.Blur,
            2 => TaskbarEffect.Acrylic,
            _ => TaskbarEffect.Transparent
        };

        bool ok = TaskbarEffects.Apply(effect, transparency.Value);
        if (!ok && IsHandleCreated)
            Text = "Win11 Taskbar Glass（应用失败，可尝试重启资源管理器）";
        else
            Text = "Win11 Taskbar Glass";
    }

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
        return key?.GetValue(AppName) is string;
    }

    private static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true)
            ?? Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(AppName, $"\"{Application.ExecutablePath}\"");
        else
            key.DeleteValue(AppName, false);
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
