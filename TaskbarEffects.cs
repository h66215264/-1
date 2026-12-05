using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Win11TaskbarGlass;

internal enum TaskbarEffect { Normal = 0, Transparent = 1, Blur = 2, Acrylic = 3 }

internal sealed record TaskbarWindowInfo(IntPtr Handle, string ClassName, string Name);
internal sealed record TaskbarApplyResult(bool Success, int TargetCount, int SucceededCount, int FailedCount, string Message, string Details);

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

    public static List<TaskbarWindowInfo> FindTaskbarWindows()
    {
        var result = new List<TaskbarWindowInfo>();
        IntPtr primary = FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) result.Add(new(primary, "Shell_TrayWnd", "主任务栏"));
        IntPtr after = IntPtr.Zero;
        while (true)
        {
            IntPtr secondary = FindWindowEx(IntPtr.Zero, after, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero) break;
            result.Add(new(secondary, "Shell_SecondaryTrayWnd", "副任务栏"));
            after = secondary;
        }
        return result;
    }

    public static TaskbarApplyResult Apply(TaskbarEffect effect, int transparencyPercent)
    {
        List<TaskbarWindowInfo> handles;
        try { handles = FindTaskbarWindows(); }
        catch (Exception ex)
        {
            return new(false, 0, 0, 0, "枚举任务栏窗口时发生异常", ex.ToString());
        }

        if (handles.Count == 0)
            return new(false, 0, 0, 0, "未找到任务栏窗口。请确认 Windows 资源管理器正在运行。", "FindWindow( Shell_TrayWnd ) 未返回窗口句柄。");

        int state = effect switch
        {
            TaskbarEffect.Normal => 0,
            TaskbarEffect.Transparent => 2,
            TaskbarEffect.Blur => 3,
            TaskbarEffect.Acrylic => 4,
            _ => 0
        };
        int alpha = 255 - (int)Math.Round(Math.Clamp(transparencyPercent, 0, 100) * 2.55);
        uint gradientColor = ((uint)alpha << 24) | 0x00202020;
        var policy = new AccentPolicy { AccentState = state, AccentFlags = 2, GradientColor = gradientColor, AnimationId = 0 };
        IntPtr memory = IntPtr.Zero;
        var details = new StringBuilder();
        int succeeded = 0, failed = 0;
        try
        {
            memory = Marshal.AllocHGlobal(Marshal.SizeOf<AccentPolicy>());
            Marshal.StructureToPtr(policy, memory, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WCA_ACCENT_POLICY,
                Data = memory,
                SizeOfData = Marshal.SizeOf<AccentPolicy>()
            };

            foreach (var window in handles)
            {
                Marshal.SetLastPInvokeError(0);
                bool ok = SetWindowCompositionAttribute(window.Handle, ref data);
                int error = Marshal.GetLastPInvokeError();
                if (ok) succeeded++; else failed++;
                details.AppendLine($"{window.Name} [{window.ClassName}] HWND=0x{window.Handle.ToInt64():X}: {(ok ? "API 调用成功" : $"API 调用失败，Win32 错误码 {error}")}");
            }

            bool success = succeeded > 0;
            string message = success
                ? $"Windows API 已接受请求：成功 {succeeded} 个，失败 {failed} 个。注意：API 成功不等于屏幕视觉效果一定生效。"
                : "Windows API 未接受效果请求。该接口属于非公开接口，可能受 Windows 版本或系统策略限制。";
            return new(success, handles.Count, succeeded, failed, message, details.ToString());
        }
        catch (DllNotFoundException ex) { return new(false, handles.Count, succeeded, failed, "缺少系统组件", ex.ToString()); }
        catch (EntryPointNotFoundException ex) { return new(false, handles.Count, succeeded, failed, "当前系统未提供所需接口", ex.ToString()); }
        catch (Exception ex) { return new(false, handles.Count, succeeded, failed, "调用任务栏效果接口时发生异常", ex.ToString()); }
        finally { if (memory != IntPtr.Zero) Marshal.FreeHGlobal(memory); }
    }
}
