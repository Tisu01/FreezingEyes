using System.Diagnostics;
using System.Runtime.InteropServices;



namespace FreezeEyes.Input;

public sealed class GlobalMouseHook : IDisposable
{
    public event Action<MouseButtons>? MouseClicked;

    public event Action<MouseButtons>? MouseReleased;

    private IntPtr _hookId = IntPtr.Zero;

    private readonly LowLevelMouseProc _proc;

    public GlobalMouseHook()
    {
        _proc = HookCallback;
    }

    public void Start()
    {
        if (_hookId != IntPtr.Zero)
        {
            return;
        }

        _hookId = SetHook(_proc);
    }

    public void Stop()
    {
        if (_hookId == IntPtr.Zero)
        {
            return;
        }

        UnhookWindowsHookEx(_hookId);

        _hookId = IntPtr.Zero;
    }

    public void Dispose()
    {
        Stop();
    }

    private IntPtr SetHook(
        LowLevelMouseProc proc)
    {
        using Process process =
            Process.GetCurrentProcess();

        using ProcessModule module =
            process.MainModule!;

        return SetWindowsHookEx(
            WH_MOUSE_LL,
            proc,
            GetModuleHandle(
                module.ModuleName),
            0);
    }

    private IntPtr HookCallback(
        int nCode,
        IntPtr wParam,
        IntPtr lParam)
    {
        if (nCode >= 0)
        {
            switch ((int)wParam)
            {
                case WM_LBUTTONDOWN:
                    MouseClicked?.Invoke(
                        MouseButtons.Left);
                    break;

                case WM_RBUTTONDOWN:
                    MouseClicked?.Invoke(
                        MouseButtons.Right);
                    break;

                case WM_MBUTTONDOWN:
                    MouseClicked?.Invoke(
                        MouseButtons.Middle);
                    break;

                case WM_LBUTTONUP:
                    MouseReleased?.Invoke(
                        MouseButtons.Left);
                    break;

                case WM_RBUTTONUP:
                    MouseReleased?.Invoke(
                        MouseButtons.Right);
                    break;

                case WM_MBUTTONUP:
                    MouseReleased?.Invoke(
                        MouseButtons.Middle);
                    break;
            }
        }

        return CallNextHookEx(
            _hookId,
            nCode,
            wParam,
            lParam);
    }

    private delegate IntPtr LowLevelMouseProc(
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    private const int WH_MOUSE_LL = 14;

    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_MBUTTONDOWN = 0x0207;

    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONUP = 0x0208;

    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelMouseProc lpfn,
        IntPtr hMod,
        uint dwThreadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(
        IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hhk,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(
        string lpModuleName);
}