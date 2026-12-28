// Bir müzik programı çalıyor mu? Yalnız ses düzeyine bakar; ses kaydetmez, ne çaldığını okumaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

public static class Ses
{
    /// Yalnız müzik programları. Tarayıcı ve video oynatıcı bilerek yok: videodaki fon müziği gerçek müzikten ayırt edilemiyor.
    static readonly string[] Muzikci = { "spotify", "applemusic", "itunes", "tidal", "deezer", "foobar2000", "musicbee", "aimp", "winamp", "youtube music" };

    static List<IAudioMeterInformation> olcer = new List<IAudioMeterInformation>();

    /// Çalan müzik programlarını bulur; varsa true.
    public static bool Bul()
    {
        Birak();
        object numara = null, aygit = null, yonetici = null, liste = null;
        try
        {
            numara = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            IMMDevice a; ((IMMDeviceEnumerator)numara).GetDefaultAudioEndpoint(0, 1, out a); aygit = a;
            Guid iid = typeof(IAudioSessionManager2).GUID;
            a.Activate(ref iid, 23, IntPtr.Zero, out yonetici);
            IAudioSessionEnumerator l; ((IAudioSessionManager2)yonetici).GetSessionEnumerator(out l); liste = l;
            int n; l.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                object o; l.GetSession(i, out o);
                bool tut = false;
                try
                {
                    var c = (IAudioSessionControl2)o;
                    int durum; c.GetState(out durum);
                    if (durum == 1)
                    {
                        uint pid; c.GetProcessId(out pid);
                        if (Muzikci.Contains(Ad((int)pid))) { olcer.Add((IAudioMeterInformation)o); tut = true; }
                    }
                }
                catch (Exception) { }
                if (!tut) Marshal.ReleaseComObject(o);
            }
        }
        catch (Exception) { }
        finally { foreach (var o in new[] { liste, yonetici, aygit, numara }) if (o != null) Marshal.ReleaseComObject(o); }
        return olcer.Count > 0;
    }

    static string Ad(int pid)
    {
        if (pid == 0) return "";
        try { using (var p = Process.GetProcessById(pid)) return p.ProcessName.ToLowerInvariant(); } catch { return ""; }
    }

    internal static Func<double> DenemeDuzeyi; // yalnız denemede: ses çalmadan

    /// Bulunan programların o anki ses düzeyi, 0 ile 1 arası.
    public static double Duzey()
    {
        if (DenemeDuzeyi != null) return DenemeDuzeyi();
        double en = 0;
        foreach (var m in olcer) { try { float f; m.GetPeakValue(out f); en = Math.Max(en, f); } catch (Exception) { } }
        return en;
    }

    public static void Birak()
    {
        foreach (var m in olcer) Marshal.ReleaseComObject(m);
        olcer.Clear();
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { void a1(); void GetDefaultAudioEndpoint(int yon, int rol, out IMMDevice d); }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { void Activate(ref Guid iid, int baglam, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2 { void a1(); void a2(); void GetSessionEnumerator(out IAudioSessionEnumerator l); }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator { void GetCount(out int n); void GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        void GetState(out int durum);
        void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11();
        void GetProcessId(out uint pid);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation { void GetPeakValue(out float f); }
}
