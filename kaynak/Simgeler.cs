// Masaüstü simgelerinin ekrandaki yeri. Yalnız konum okunur; ad okunmaz, hiçbir şey taşınmaz.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;

public static class Simgeler
{
    public static string SonHata;
    internal static List<Rect> Deneme;

    /// Simge resimlerinin ekran dikdörtgenleri; okunamazsa boş liste.
    public static List<Rect> Oku()
    {
        if (Deneme != null) return Deneme;
        var l = new List<Rect>();
        object pencereler = null, masa = null, tarayici = null, gorunum = null;
        IntPtr eskiDpi = IntPtr.Zero;
        try { eskiDpi = SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch { }
        try
        {
            pencereler = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
            object bos = 0, bos2 = null; int h; // 0 = masaüstü
            masa = ((IShellWindows)pencereler).FindWindowSW(ref bos, ref bos2, 8, out h, 1);
            Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), iid = new Guid("000214E2-0000-0000-C000-000000000046");
            ((IServis)masa).QueryService(ref sid, ref iid, out tarayici);
            ((IShellBrowser)tarayici).QueryActiveShellView(out gorunum);
            IntPtr hv; ((IOlePencere)gorunum).GetWindow(out hv);
            IntPtr lv = FindWindowEx(hv, IntPtr.Zero, "SysListView32", null);
            if (!IsWindowVisible(lv)) return l;
            var kose = new POINT(); ClientToScreen(lv, ref kose);
            var v = (IFolderView)gorunum;
            var v2 = gorunum as IFolderView2;
            int mod = 0, boy = 48; if (v2 != null) v2.GetViewModeAndIconSize(out mod, out boy);
            int n; v.ItemCount(2, out n);
            for (int i = 0; i < n && i < 400; i++)
            {
                IntPtr pidl; v.Item(i, out pidl);
                POINT p; v.GetItemPosition(pidl, out p);
                Marshal.FreeCoTaskMem(pidl);
                l.Add(new Rect(kose.x + p.x, kose.y + p.y, boy, boy));
            }
        }
        catch (Exception e) { SonHata = e.ToString(); }
        finally
        {
            foreach (var o in new[] { gorunum, tarayici, masa, pencereler }) if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o);
            if (eskiDpi != IntPtr.Zero) SetThreadDpiAwarenessContext(eskiDpi);
        }
        return l;
    }

    /// Gerçek pikselden programın gördüğü piksele. Ölçeği ana ekrandan farklı ekranda ikisi ayrıdır.
    public static Rect Cevir(Rect r)
    {
        try
        {
            IntPtr eski = SetThreadDpiAwarenessContext(new IntPtr(-4)), ekran;
            var gercek = new MONITORINFO { boy = 40 }; var gorunen = new MONITORINFO { boy = 40 };
            bool oldu;
            try { ekran = MonitorFromPoint(new POINT { x = (int)(r.X + r.Width / 2), y = (int)(r.Y + r.Height / 2) }, 2); oldu = GetMonitorInfo(ekran, ref gercek); }
            finally { if (eski != IntPtr.Zero) SetThreadDpiAwarenessContext(eski); }
            if (!oldu || !GetMonitorInfo(ekran, ref gorunen) || gercek.r == gercek.l) return r;
            double k = (gorunen.r - gorunen.l) / (double)(gercek.r - gercek.l);
            return new Rect(gorunen.l + (r.X - gercek.l) * k, gorunen.t + (r.Y - gercek.t) * k, r.Width * k, r.Height * k);
        }
        catch (EntryPointNotFoundException) { return r; } // eski Windows 10
    }

    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int boy, l, t, r, b, l2, t2, r2, b2, bayrak; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT p, int f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO m);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr ust, IntPtr sonra, string sinif, string ad);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);

    [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IShellWindows
    {
        int Count { get; }
        [return: MarshalAs(UnmanagedType.IDispatch)] object Item(object i);
        [return: MarshalAs(UnmanagedType.IUnknown)] object _NewEnum();
        void Register([MarshalAs(UnmanagedType.IDispatch)] object p, int h, int s, out int c);
        void RegisterPending(int t, ref object l, ref object r, int s, out int c);
        void Revoke(int c);
        void OnNavigate(int c, ref object l);
        void OnActivated(int c, bool a);
        [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW(ref object yer, ref object kok, int sinif, out int hwnd, int secenek);
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServis { void QueryService(ref Guid sid, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }

    [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOlePencere { void GetWindow(out IntPtr h); }

    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser
    {
        void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12();
        void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object v);
    }

    [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView
    {
        void a1(); void a2(); void a3();
        void Item(int i, out IntPtr pidl);
        void ItemCount(uint b, out int n);
        void a6(); void a7(); void a8();
        void GetItemPosition(IntPtr pidl, out POINT p);
    }

    [ComImport, Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView2
    {
        void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); // IFolderView
        void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7(); void b8(); void b9(); void b10(); void b11(); void b12(); void b13(); void b14(); void b15(); void b16(); void b17(); void b18(); void b19();
        void GetViewModeAndIconSize(out int mod, out int boy);
    }
}
