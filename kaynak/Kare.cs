// Ekranın her yenilenmesinde bir kez haber verir (144 Hz ekranda saniyede 144).
// Dinleyen kalmayınca iş parçacığı uyur, hiç işlemci harcamaz.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

public static class Kare
{
    /// Ana ekranın yenilenme hızı.
    public static readonly double Hz = Oku();

    static double Oku()
    {
        IntPtr d = GetDC(IntPtr.Zero); int h = GetDeviceCaps(d, 116); ReleaseDC(IntPtr.Zero, d);
        return h > 1 ? h : 60;
    }

    static Action dinleyen;
    static Thread is_;
    static readonly ManualResetEvent acik = new ManualResetEvent(false);
    static int bekleyen;

    public static void Ekle(Action a)
    {
        dinleyen -= a; dinleyen += a;
        if (is_ == null)
        {
            var d = Dispatcher.CurrentDispatcher;
            is_ = new Thread(delegate() { Dongu(d); }) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "Kare" };
            is_.Start();
        }
        if (!acik.WaitOne(0)) { timeBeginPeriod(1); acik.Set(); }
    }

    public static void Cikar(Action a)
    {
        dinleyen -= a;
        if (dinleyen == null && acik.WaitOne(0)) { acik.Reset(); timeEndPeriod(1); }
    }

    static void Dongu(Dispatcher d)
    {
        var s = new Stopwatch();
        while (true)
        {
            acik.WaitOne();
            s.Restart();
            // Ekran kapalıysa DwmFlush hemen döner; boşa dönmesin
            if (DwmFlush() != 0 || s.Elapsed.TotalMilliseconds < 0.5) Thread.Sleep(4);
            // Önceki kare daha işlenmediyse üst üste yığma
            if (Interlocked.Exchange(ref bekleyen, 1) == 0)
                d.BeginInvoke(DispatcherPriority.Render, new Action(delegate { Interlocked.Exchange(ref bekleyen, 0); var a = dinleyen; if (a != null) a(); }));
        }
    }

    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr d, int i);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
}
