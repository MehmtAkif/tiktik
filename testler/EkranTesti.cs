// Farklı ölçekli ekranlar; tek ekranda yalnız o ekran denenir.
// G: özel alanı okur, S: yazar, C: özel işlevi çağırır, De: sonucu yazar.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

public static class EkranTesti
{
    const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, int[] r);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, int[] m);
    delegate bool Mp(IntPtr h, IntPtr d, IntPtr r, IntPtr p);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr d, IntPtr c, Mp p, IntPtr l);
    static Widget w;
    static Tiktik t;
    static int gec, top;
    static object G(object o, string n){ return o.GetType().GetField(n, F).GetValue(o); }
    static void S(string n, object v){ typeof(Tiktik).GetField(n, F).SetValue(t, v); }
    static object C(string n, params object[] a){ return typeof(Tiktik).GetMethod(n, F).Invoke(t, a); }
    static double D(string n){ return (double)G(t, n); }
    static void Bekle(double sn)
    {
        var f = new DispatcherFrame();
        var z = new DispatcherTimer(DispatcherPriority.Normal){ Interval = TimeSpan.FromSeconds(sn)};
        z.Tick += delegate
        {
            z.Stop();
            f.Continue = false;
        };
        z.Start();
        Dispatcher.PushFrame(f);
    }
    static void B(string a, bool ok, string ek)
    {
        top++;
        if(ok) gec++;
        Console.WriteLine((ok?"gecti  ":"KALDI  ")+a+"  "+ek);
    }
    static T Fiz<T>(Func<T> f)
    {
        var e = SetThreadDpiAwarenessContext(new IntPtr(-4));
        try{ return f(); } finally{ SetThreadDpiAwarenessContext(e); }
    }
    static int[] M(IntPtr h)
    {
        var m = new int[10];
        m[0] = 40;
        GetMonitorInfo(h, m);
        return m;
    }
    static int[] Pen()
    {
        var r = new int[4];
        GetWindowRect((IntPtr)G(t, "hwnd"), r);
        return r;
    }
    [STAThread] public static void Main(string[] a)
    {
        try{ Git(a[0]); }catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Console.WriteLine(gec+"/"+top);
        Environment.Exit(0);
    }
    static void Git(string dir)
    {
        Directory.CreateDirectory(dir);
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Tiktik.DenemeTusu = false;
        File.WriteAllText(Path.Combine(dir, "ayarlar.json"), "{\"dans\":false,\"hatirlat\":false,\"dolassin\":false}");
        File.WriteAllText(Path.Combine(dir, "gorevler.json"), "{\"gorevler\":[]}");
        Tiktik.DenemeFaresi = new Point(1200, 700);
        w = new Widget(dir);
        w.Goster();
        t = (Tiktik)G(w, "tiktik");
        ((DispatcherTimer)G(t, "muzikBak")).Stop();
        Bekle(1.5);
        Console.WriteLine("simge okunan "+Simgeler.Oku().Count+" hata="+Simgeler.SonHata);
        var ms = new List<IntPtr>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (h, d, r, p) =>
        {
            ms.Add(h);
            return true;
        }, IntPtr.Zero);
        foreach(var h in ms)
        {
            int[] l = M(h), f = Fiz(() => M(h));
            double k = (f[3]-f[1])/(double)(l[3]-l[1]);
            string ad = "ekran "+f[1]+","+f[2]+" "+(f[3]-f[1])+"x"+(f[4]-f[2])+" kat "+k.ToString("0.00");
            Console.WriteLine("== "+ad+" | uygulamaya gorunen "+l[1]+","+l[2]+" "+(l[3]-l[1])+"x"+(l[4]-l[2]));
            // yere otur: ayak gercek pikselde gorev cubugunun ustunde mi
            S("alan", new Rect(l[5], l[6], l[7]-l[5], l[8]-l[6]));
            S("x", (l[5]+l[7])/2.0);
            C("Oturt", C("Zemin"));
            C("Tasi");
            Bekle(0.4);
            var log = Pen();
            var fz = Fiz(() => Pen());
            double ayakY = Convert.ToDouble(typeof(Tiktik).GetField("AyakY", F).GetValue(t)), ayakX = Convert.ToDouble(typeof(Tiktik).GetField("AyakX", F).GetValue(t));
            double fy = fz[1]+ayakY*k, fx = fz[0]+ayakX*k;
            B("yerde durur", Math.Abs(fy-f[8]) <= 3, "ayak "+fy.ToString("0")+" yer "+f[8]);
            // gercek pikselde bilinen yerdeki simgenin ustune oturur
            var sim = new Rect(f[1]+ (f[3]-f[1])*0.6, f[2]+(f[4]-f[2])*0.5, 48*k, 48*k);
            Simgeler.Deneme = new List<Rect>{ sim};
            S("simgeAn", -99.0);
            var liste = (List<Rect>)C("SimgeleriAl");
            if(liste.Count == 0)
            {
                B("simgeyi gorur", false, "liste bos");
                continue;
            }
            object yer = typeof(Tiktik).GetMethod("SimgeYeri", F).Invoke(null, new object[]{ liste[0]});
            C("Oturt", yer);
            S("x", liste[0].X+liste[0].Width/2);
            C("Tasi");
            Bekle(0.4);
            fz = Fiz(() => Pen());
            fy = fz[1]+ayakY*k;
            fx = fz[0]+ayakX*k;
            B("klasorun ustune oturur", Math.Abs(fy-sim.Y) <= 8 && Math.Abs(fx-(sim.X+sim.Width/2)) <= 8, "ayak "+fx.ToString("0")+","+fy.ToString("0")+"  klasor "+(sim.X+sim.Width/2).ToString("0")+","+sim.Y.ToString("0"));
            Simgeler.Deneme = new List<Rect>();
        }
        // fareyle ekranlar arasi: ayni gercek hizla tek ekranda ve sinirdan gecerken
        var m = ms.Select(h => new{ l = M(h), f = Fiz(() => M(h))}).OrderBy(z => z.f[1]).ToList();
        if(m.Count<2) return;
        Func<double, Point> Uyg = gx =>
        {
            var e = m.First(z => gx<z.f[3] || z == m.Last());
            double k = (e.f[3]-e.f[1])/(double)(e.l[3]-e.l[1]);
            return new Point(Math.Floor(e.l[1]+(gx-e.f[1])/k), 500);
        };
        double sinir = m[1].f[1];
        foreach(var yon in new[]{ 1, -1}) foreach(bool gec2 in new[]{ false, true})
        {
            double bas = gec2?sinir-yon*240:sinir+900-yon*240;
            Tiktik.DenemeFaresi = Uyg(bas);
            C("Tut");
            Bekle(0.6);
            double ac = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while(sw.Elapsed.TotalSeconds<0.6)
            {
                Tiktik.DenemeFaresi = Uyg(bas+yon*500*sw.Elapsed.TotalSeconds);
                Bekle(0.004);
                ac = Math.Max(ac, Math.Abs(D("aci")));
                if(gec2 && sw.Elapsed.TotalSeconds>0.52) break;
            }
            C("Firlat");
            double v = D("vx");
            Console.WriteLine((yon>0?"saga":"sola")+(gec2?" sinirdan":" tek ekranda")+": en cok egim "+ac.ToString("0")+" derece, firlama hizi "+v.ToString("0"));
            if(gec2) B("sinirda savrulmaz", ac<60 && Math.Abs(v)<900 && Math.Sign(v) == yon, "");
            Bekle(1.5);
            var alan = (Rect)G(t, "alan");
            B("ekranin icinde kalir", D("x") >= alan.Left && D("x") <= alan.Right && D("y") <= alan.Bottom+1, "x="+D("x").ToString("0"));
        }
    }
}
