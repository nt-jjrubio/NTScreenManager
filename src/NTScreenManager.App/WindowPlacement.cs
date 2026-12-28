using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Interop;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace NTScreenManager.App;

/// <summary>
/// Coloca ventanas en píxeles físicos. Con monitores de distinta escala, Left y Top de WPF no bastan para
/// elegir el monitor.
/// </summary>
internal static class WindowPlacement
{
    private const int Margin = 12;

    /// <summary>Junto a la bandeja: en el monitor del cursor y en el borde de la barra de tareas más cercano.</summary>
    public static void PlaceNear(Window window, System.Drawing.Point cursor) => Place(window, cursor, (area, size) =>
    {
        var x = Math.Clamp(cursor.X - (size.Width / 2), area.Left + Margin, Math.Max(area.Left + Margin, area.Right - size.Width - Margin));
        var y = cursor.Y > (area.Top + area.Bottom) / 2 ? area.Bottom - size.Height - Margin : area.Top + Margin;
        return new System.Drawing.Point(x, y);
    });

    /// <summary>En el centro del monitor principal, que siempre está activo.</summary>
    public static void CenterOnPrimary(Window window) => Place(window, new System.Drawing.Point(0, 0), (area, size) =>
        new System.Drawing.Point(
            area.Left + ((area.Width - size.Width) / 2),
            area.Top + ((area.Height - size.Height) / 2)));

    /// <summary>Esquinas redondeadas en ventanas sin borde. Windows 10 no las admite y lo ignora.</summary>
    public static unsafe void RoundCorners(Window window)
    {
        var preference = DWM_WINDOW_CORNER_PREFERENCE.DWMWCP_ROUND;
        _ = PInvoke.DwmSetWindowAttribute(
            Handle(window),
            DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE,
            &preference,
            sizeof(DWM_WINDOW_CORNER_PREFERENCE));
    }

    private static void Place(Window window, System.Drawing.Point near, Func<Rectangle, System.Drawing.Size, System.Drawing.Point> locate)
    {
        var handle = Handle(window);
        var info = new MONITORINFO { cbSize = (uint)Unsafe.SizeOf<MONITORINFO>() };
        PInvoke.GetMonitorInfo(PInvoke.MonitorFromPoint(near, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTOPRIMARY), ref info);
        var area = Rectangle.FromLTRB(info.rcWork.left, info.rcWork.top, info.rcWork.right, info.rcWork.bottom);

        // Primero se lleva al monitor, para que WPF calcule el tamaño con su escala, y después a su sitio.
        Move(handle, area.Location);
        window.UpdateLayout();
        PInvoke.GetWindowRect(handle, out var rect);
        Move(handle, locate(area, new System.Drawing.Size(rect.right - rect.left, rect.bottom - rect.top)));
    }

    private static void Move(HWND handle, System.Drawing.Point position) => PInvoke.SetWindowPos(
        handle, HWND.Null, position.X, position.Y, 0, 0,
        SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);

    private static HWND Handle(Window window) => new(new WindowInteropHelper(window).EnsureHandle());
}
