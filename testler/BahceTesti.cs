// Bahçe: günlük kayıt, aşamalar, eski günlerin doldurulması, aylar, pencere ve bozuk dosya.
// G: özel alanı okur, C: özel işlevi çağırır, De: sonucu yazar.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public static class BahceTesti
{
    const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    static object G(object o, string n)
    {
        var t = o.GetType();
        while(t != null)
        {
            var f = t.GetField(n, F);
            if(f != null) return f.GetValue(o);
            t = t.BaseType;
        }
        throw new Exception(n);
    }
    static object C(object o, string n, params object[] a){ return o.GetType().GetMethod(n, F).Invoke(o, a); }
    static void Bekle(double sn)
    {
        var f = new DispatcherFrame();
        var z = new DispatcherTimer{ Interval = TimeSpan.FromSeconds(sn)};
        z.Tick += delegate
        {
            z.Stop();
            f.Continue = false;
        };
        z.Start();
        Dispatcher.PushFrame(f);
    }
    static int gec, top;
    static void De(string ad, bool ok)
    {
        top++;
        if(ok) gec++;
        Console.WriteLine((ok?"gecti  ":"KALDI  ")+ad);
    }
    static string dir;
    static void Cek(object p, string ad)
    {
        Bekle(0.35);
        var w = (Window)G(p, "pencere");
        var r = new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth*1.5), (int)Math.Ceiling(w.ActualHeight*1.5), 144, 144, PixelFormats.Pbgra32);
        var v = new DrawingVisual();
        using(var d = v.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 95, 110)), null, new Rect(0, 0, w.ActualWidth, w.ActualHeight));
            d.DrawRectangle(new VisualBrush((Visual)w.Content){ Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w.ActualWidth, w.ActualHeight)}, null, new Rect(0, 0, w.ActualWidth, w.ActualHeight));
        }
        r.Render(v);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(r));
        using(var s = File.Create(Path.Combine(dir, ad+".png"))) e.Save(s);
    }

    static void S(object o, string n, object v){ o.GetType().GetField(n, F).SetValue(o, v); }

    [STAThread] public static void Main(string[] a)
    {
        dir = a[0]; Directory.CreateDirectory(dir);
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Simgeler.Deneme = new List<Rect>();
        try{ Calis(); } catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static string Asamalar(Bahce b, DateTime bas, int n){ return string.Concat(Enumerable.Range(0, n).Select(i => b.Al(bas.AddDays(i))).Select(g => g == null ? "-" : g.Asama.ToString())); }

    static void Calis()
    {
        De("asamalar", Bahce.Asama(0, 0) == 0 && Bahce.Asama(0, 5) == 0 && Bahce.Asama(1, 5) == 1 && Bahce.Asama(2, 4) == 2 && Bahce.Asama(2, 5) == 1 && Bahce.Asama(3, 5) == 2 && Bahce.Asama(5, 5) == 3 && Bahce.Asama(1, 1) == 3);
        DateTime an = new DateTime(2026, 12, 31, 14, 0, 0);
        Tiktik.DenemeSaati = () => an;
        string veri = Path.Combine(dir, "veri"); Directory.CreateDirectory(veri);
        string yol = Path.Combine(veri, "bahce.json"), liste = Path.Combine(veri, "gorevler.json");
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"Noel şapkası\",\"karakter\":\"kulakli\"}");
        File.WriteAllText(liste, "{\"gorevler\":[{\"metin\":\"Su\",\"tekrar\":\"hergun\",\"bitenler\":[\"2026-12-28\",\"2026-12-29\"]},{\"metin\":\"Spor\",\"tekrar\":\"haftalik\",\"gunler\":[2],\"bitenler\":[]},{\"metin\":\"Odev\",\"tekrar\":\"yok\",\"tarih\":\"2026-12-28\",\"bitenler\":[\"2026-12-30\"]},{\"metin\":\"Kalan\",\"tekrar\":\"yok\",\"tarih\":\"2026-12-30\"},{\"metin\":\"Bugunku\",\"tekrar\":\"yok\",\"tarih\":\"2026-12-31\"}]}");
        var w = new Widget(veri); w.Goster(); Bekle(0.4);
        var b = (Bahce)G(w, "bahce");
        // 28: Su bitti, Odev bekledi -> 1/2; 29 ayni; 30: Odev bitti, Su ve Kalan bekledi -> 1/3; bugun 0/3 (Su, Kalan, Bugunku)
        De("eski gunler listeden cikar: "+Asamalar(b, new DateTime(2026, 12, 27), 6), Asamalar(b, new DateTime(2026, 12, 27), 6) == "-2210-");
        De("bugunun sayisi", b.Al(an).Biten == 0 && b.Al(an).Toplam == 3);

        Func<string, Gorev> is_ = m => w.Gorevler.First(g => g.metin == m);
        Action<string, bool> tik = (m, acik) => { w.Degistir(is_(m).id, x => { x.bitenler.Remove(Widget.Anahtar(an)); if(acik) x.bitenler.Add(Widget.Anahtar(an)); }); C(w, "Say", !acik); };
        tik("Su", true); De("ilk is filiz", b.Al(an).Asama == 1);
        tik("Kalan", true); De("yarisi cicek", b.Al(an).Asama == 2);
        tik("Bugunku", true); De("hepsi agac", b.Al(an).Asama == 3);
        w.YeniIs("Sonradan eklenen", "bugun"); De("yeni is agaci kucultmez", b.Al(an).Asama == 3 && b.Al(an).Toplam == 4);
        w.Sil(is_("Bugunku").id); De("biten is silinince kalir", b.Al(an).Asama == 3 && b.Al(an).Biten == 3);
        w.GeriAl();
        tik("Kalan", false); De("tik geri alininca kuculur", b.Al(an).Asama == 2 && b.Al(an).Biten == 2);
        De("dosyadan ayni gelir", Asamalar(new Bahce(veri), new DateTime(2026, 12, 28), 4) == "2212");

        an = new DateTime(2027, 1, 1, 0, 0, 30); C(w, "DakikaBak"); Bekle(0.2);
        De("gece yarisi yeni gun, dun durur", b.Al(an).Asama == 0 && b.Al(new DateTime(2026, 12, 31)).Asama == 2);
        an = new DateTime(2027, 1, 5, 9, 0, 0); C(w, "DakikaBak"); Bekle(0.2);
        De("kapali gunler toprak kalir: "+Asamalar(b, new DateTime(2027, 1, 1), 6), Asamalar(b, new DateTime(2027, 1, 1), 6) == "00000-");
        tik("Su", true); De("yeni gunde filiz", b.Al(an).Asama == 1);

        File.WriteAllText(yol, "{bozuk"); var bz = new Bahce(veri);
        De("bozuk dosya: yedeklenir, bos baslar", bz.Ilk == null && File.Exists(yol+".bozuk"));
        bz.Yaz(an, 1, 4, false, w.Gorevler); De("bozuk dosya listeden yeniden kurulur", bz.Al(new DateTime(2026, 12, 30)).Asama == 1 && new Bahce(veri).Ilk == new DateTime(2026, 12, 28));

        // Pencere
        De("menude bahce", ((ContextMenu)C(w, "AyarMenusu")).Items.OfType<MenuItem>().Any(m => (string)m.Header == "Bahçe"));
        C(w, "BahceAc"); Bekle(0.3);
        var p = (BahcePenceresi)G(w, "bahcePenceresi");
        Func<string> ad = () => ((TextBlock)G(p, "ad")).Text, alt = () => ((TextBlock)G(p, "alt")).Text;
        De("Ocak bahcesi: "+alt(), ad() == "Ocak bahçesi" && alt() == "1 filiz");
        De("gelecek aya gidilmez, gecmise gidilir", !(bool)C(p, "Var", 1) && (bool)C(p, "Var", -1));
        De("bitkinin ustunde o gun yazar", (string)C(p, "GunYazisi", new Point(57*3, 30*3), an) == "5 Ocak Salı  ·  1/4 iş bitti");
        De("gelecek gunde ve boslukta yazmaz", C(p, "GunYazisi", new Point(69*3, 30*3), an) == null && C(p, "GunYazisi", new Point(300, 5), an) == null);
        tik("Kalan", true); De("acikken tik atilinca buyur: "+alt(), alt() == "1 çiçek");
        C(p, "Git", -1); De("Aralik: "+ad()+", "+alt(), ad() == "Aralık 2026 bahçesi" && alt() == "3 çiçek, 1 filiz" && !(bool)C(p, "Var", -1));
        De("eski ayda sulamaz", !((DispatcherTimer)G(p, "su")).IsEnabled);
        C(p, "Git", -1); De("ilk aydan geri gidilmez", ad() == "Aralık 2026 bahçesi");
        C(p, "Git", 1); De("bu ayda sular", ((DispatcherTimer)G(p, "su")).IsEnabled);

        // Resimler: dolu aylar
        var gunler = (SortedDictionary<string, Bahce.Gun>)G(b, "gunler");
        var zar = new Random(3);
        for(var d = new DateTime(2026, 1, 1); d <= new DateTime(2027, 1, 5); d = d.AddDays(1)) { int as_ = new[]{ 0, 1, 1, 2, 2, 2, 3, 3, 3 }[zar.Next(9)]; gunler[Widget.Anahtar(d)] = new Bahce.Gun{ Biten = as_, Toplam = 3, Asama = as_ }; }
        var t0 = System.Diagnostics.Stopwatch.StartNew(); for(int i = 0; i<20; i++) BahceResmi.Ciz(b, new DateTime(2026, 5, 1), an); De("cizim hizli ("+t0.ElapsedMilliseconds/20+" ms)", t0.ElapsedMilliseconds/20 < 40);
        foreach(var z in new[]{ new[]{ 2027, 1, 5 }, new[]{ 2026, 4, 24 }, new[]{ 2026, 7, 11 }, new[]{ 2026, 10, 22 } })
        { an = new DateTime(z[0], z[1], z[2], 12, 0, 0); S(p, "ay", new DateTime(z[0], z[1], 1)); p.Ciz(); Cek(p, "ay-"+z[1]); }
        an = new DateTime(2027, 1, 5, 12, 0, 0); w.Ayar.gorunum = "acik"; w.RenkleriKur(); Dil.Kur("en"); w.GozlukAyarla(true);
        S(p, "ay", new DateTime(2026, 5, 1)); p.Ciz(); De("Ingilizce: "+ad()+", "+alt(), ad() == "May 2026 garden" && alt().Contains("trees")); Cek(p, "ay-en");
        ((Window)G(p, "pencere")).Close(); De("kapaninca durur", G(w, "bahcePenceresi") == null && !((DispatcherTimer)G(p, "su")).IsEnabled);

        // İlk kez kuran biri
        Dil.Kur("tr"); string bos = Path.Combine(dir, "bos"); Directory.CreateDirectory(bos);
        File.WriteAllText(Path.Combine(bos, "ayarlar.json"), "{\"dil\":\"tr\"}"); File.WriteAllText(Path.Combine(bos, "gorevler.json"), "{\"gorevler\":[]}");
        var w2 = new Widget(bos); w2.Goster(); C(w2, "BahceAc"); Bekle(0.2);
        De("bos bahce yol gosterir", ((TextBlock)G(G(w2, "bahcePenceresi"), "alt")).Text == "Bugün bir iş bitir, ilk filiz çıksın.");
    }
}
