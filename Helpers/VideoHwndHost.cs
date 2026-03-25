using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AgoraVideoCall.Helpers;

/// <summary>
/// WPF HwndHost that creates a native Win32 child window suitable for
/// Agora video rendering. Expose <see cref="VideoHandle"/> to pass to
/// Agora's <c>VideoCanvas.view</c>.
/// </summary>
public sealed class VideoHwndHost : HwndHost
{
    private IntPtr _hwndHost;

    /// <summary>The native window handle used for Agora video rendering.</summary>
    public IntPtr VideoHandle => _hwndHost;

    // Win32 constants
    private const int WS_CHILD = 0x40000000;
    private const int WS_VISIBLE = 0x10000000;
    private const int WS_CLIPSIBLINGS = 0x04000000;
    private const int WS_CLIPCHILDREN = 0x02000000;

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(
        int dwExStyle,
        string lpClassName,
        string lpWindowName,
        int dwStyle,
        int x, int y,
        int nWidth, int nHeight,
        IntPtr hWndParent,
        IntPtr hMenu,
        IntPtr hInstance,
        IntPtr lpParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int nWidth, int nHeight, bool bRepaint);

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        int width = (int)ActualWidth > 0 ? (int)ActualWidth : 320;
        int height = (int)ActualHeight > 0 ? (int)ActualHeight : 240;

        _hwndHost = CreateWindowEx(
            0,
            "Static",
            string.Empty,
            WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS | WS_CLIPCHILDREN,
            0, 0,
            width, height,
            hwndParent.Handle,
            IntPtr.Zero,
            IntPtr.Zero,
            IntPtr.Zero);

        return new HandleRef(this, _hwndHost);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        DestroyWindow(hwnd.Handle);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (_hwndHost != IntPtr.Zero)
        {
            MoveWindow(_hwndHost, 0, 0, (int)sizeInfo.NewSize.Width, (int)sizeInfo.NewSize.Height, true);
        }
    }
}
