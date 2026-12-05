using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Win11TaskbarGlass;

internal enum TaskbarEffect { Normal = 0, Transparent = 1, Blur = 2, Acrylic = 3 }

internal sealed record TaskbarApplyResult(bool Success, int TargetCount, string Message);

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
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? className, string? windowName);

    public static TaskbarApplyResult Apply(TaskbarEffect effect, int transparencyPercent)
    {
        var handles = FindTaskbarWindows();
        if (handles.Count == 0)
            return new(false, 0, "未找到 Shell_TrayWnd。请确认 Windows 资源管理器正在运行。");

        int state = effect switch
        {
            TaskbarEffect.Normal => 0,
            TaskbarEffect.Transparent => 2,
            TaskbarEffect.Blur => 3,
            TaskbarEffect.Acrylic => 4,
            _ => 0
        };

        // AccentPolicy 的颜色格式为 AABBGGRR；透明度滑块控制叠加色的 Alpha。
        int alpha = 255 - (int)Math.Round(Math.Clamp(transparencyPercent, 0, 100) * 2.55);
        uint gradientColor = ((uint)alpha << 24) | 0x00202020;
        var policy = new AccentPolicy { AccentState = state, AccentFlags = 2, GradientColor = gradientColor, AnimationId = 0 };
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

            int succeeded = 0;
            int lastError = 0;
            foreach (var hwnd in handles)
            {
                Marshal.SetLastPInvokeError(0);
                if (SetWindowCompositionAttribute(hwnd, ref data)) succeeded++;
                else lastError = Marshal.GetLastPInvokeError();
            }

            if (succeeded > 0)
                return new(true, succeeded, "");

            var os = Environment.OSVersion.Version;
            string error = lastError == 0 ? "系统接口未接受该效果（未返回 Win32 错误码）。" : $"Win32 错误码：{lastError}。";
            return new(false, 0, $"{error}当前系统：Windows {os}. 此效果使用 Windows 非公开接口，LTSC 版本可能不支持或被系统策略限制。可尝试重启资源管理器后再应用。");
        }
        catch (DllNotFoundException ex)
        {
            return new(false, 0, $"缺少系统组件：{ex.Message}");
        }
        catch (EntryPointNotFoundException ex)
        {
            return new(false, 0, $"当前系统未提供所需接口：{ex.Message}");
        }
        catch (Exception ex)
        {
            return new(false, 0, $"{ex.GetType().Name}：{ex.Message}");
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    private static List<IntPtr> FindTaskbarWindows()
    {
        var result = new List<IntPtr>();
        IntPtr primary = FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) result.Add(primary);
        IntPtr after = IntPtr.Zero;
        while (true)
        {
            IntPtr secondary = FindWindowEx(IntPtr.Zero, after, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero) break;
            result.Add(secondary);
            after = secondary;
        }
        return result;
    }
}
