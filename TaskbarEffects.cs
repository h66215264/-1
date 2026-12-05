using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Win11TaskbarGlass;

internal enum TaskbarEffect
{
    Normal = 0,
    Transparent = 1,
    Blur = 2,
    Acrylic = 3
}

internal static class TaskbarEffects
{
    private const int WCA_ACCENT_POLICY = 19;

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowCompositionAttribute(
        IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("user32.dll")]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    public static bool Apply(TaskbarEffect effect, int transparencyPercent)
    {
        IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero)
            return false;

        // Accent states: disabled=0, transparent gradient=2, blur=3, acrylic=4.
        int state = effect switch
        {
            TaskbarEffect.Normal => 0,
            TaskbarEffect.Transparent => 2,
            TaskbarEffect.Blur => 3,
            TaskbarEffect.Acrylic => 4,
            _ => 0
        };

        // The alpha channel controls the tint strength. Color is a subtle dark tint.
        int alpha = 255 - (int)Math.Round(Math.Clamp(transparencyPercent, 0, 100) * 2.55);
        uint gradientColor = ((uint)alpha << 24) | 0x00202020;

        var policy = new AccentPolicy
        {
            AccentState = state,
            AccentFlags = 2,
            GradientColor = gradientColor,
            AnimationId = 0
        };

        IntPtr memory = Marshal.AllocHGlobal(Marshal.SizeOf<AccentPolicy>());
        try
        {
            Marshal.StructureToPtr(policy, memory, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WCA_ACCENT_POLICY,
                Data = memory,
                SizeOfData = Marshal.SizeOf<AccentPolicy>()
            };
            return SetWindowCompositionAttribute(taskbar, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    public static void RestartExplorer()
    {
        foreach (var process in Process.GetProcessesByName("explorer"))
        {
            try { process.Kill(); } catch { }
        }
        Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
    }
}
