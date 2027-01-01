// Odak sayacı: başlatma, süre, haber, mola, yeni tur ve masadaki görünüş.
// G: özel alanı okur, S: yazar, C: özel işlevi çağırır, De: sonucu yazar.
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

public static class OdakTesti
{
    const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    static Tiktik t;
    static Type T = typeof(Tiktik);
    static object G(string n){ return T.GetField(n, F).GetValue(t); }
    static double D(string n){ return (double)G(n); }
    static void S(string n, object v){ T.GetField(n, F).SetValue(t, v); }
    static object C(string n, params object[] a){ return T.GetMethod(n, F).Invoke(t, a); }
    static string dir;
    static List<KeyValuePair<string, BitmapSource>> kareler = new List<KeyValuePair<string, BitmapSource>>();
    static void Cek(string ad)
    {
        var w = (Window)G("pencere");
        var k = (FrameworkElement)w.Content;
        k.Measure(new Size(170, 150));
        k.Arrange(new Rect(0, 0, 170, 150));
        k.UpdateLayout();
        var r = new RenderTargetBitmap(170, 150, 96, 96, PixelFormats.Pbgra32);
        r.Render(k);
        r.Freeze();
        kareler.Add(new KeyValuePair<string, BitmapSource>(ad, r));
    }
    static void Sayfa(string dosya, int sut)
    {
        int sat = (kareler.Count+sut-1)/sut;
        var v = new DrawingVisual();
        using(var d = v.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 95, 110)), null, new Rect(0, 0, sut*180, sat*180));
            for(int i = 0; i<kareler.Count; i++)
            {
                double x = i%sut*180+5, y = i/sut*180+22;
                d.DrawImage(kareler[i].Value, new Rect(x, y, 170, 150));
                d.DrawLine(new Pen(Brushes.DarkGray, 1), new Point(x, y+132.5), new Point(x+170, y+132.5));
                d.DrawText(new FormattedText(kareler[i].Key, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12, Brushes.White), new Point(x, y-18));
            }
        }
        var r = new RenderTargetBitmap(sut*180, sat*180, 96, 96, PixelFormats.Pbgra32);
        r.Render(v);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(r));
        using(var f = File.Create(Path.Combine(dir, dosya))) e.Save(f);
        kareler.Clear();
    }
    static object WG(Widget w, string n){ return typeof(Widget).GetField(n, F).GetValue(w); }
    static void De(string ad, bool ok){ Console.WriteLine((ok ? "gecti  " : "KALDI  ")+ad); }
    static void Bekle(double sn)
    {
        var f = new DispatcherFrame();
        var z = new DispatcherTimer{ Interval = TimeSpan.FromSeconds(sn) };
        z.Tick += delegate{ z.Stop(); f.Continue = false; };
        z.Start();
        Dispatcher.PushFrame(f);
    }
    static bool Olana(Func<bool> k, double sn)
    {
        for(double i = 0; i<sn && !k(); i += 0.1) Bekle(0.1);
        return k();
    }
    static string Yazi{ get{ return ((Border)G("balonYazi")).Visibility == Visibility.Visible ? ((TextBlock)G("yazi")).Text : ""; } }
    static Hal H{ get{ return (Hal)G("hal"); } }
    static string Menu(Widget w){ return string.Join("|", ((ContextMenu)typeof(Widget).GetMethod("AyarMenusu", F).Invoke(w, null)).Items.OfType<MenuItem>().Select(m => (string)m.Header)); }
    static void Sec(Widget w, string ad){ ((ContextMenu)typeof(Widget).GetMethod("AyarMenusu", F).Invoke(w, null)).Items.OfType<MenuItem>().First(m => ((string)m.Header).StartsWith(ad)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); }
    static void Tik(int kez){ S("cift", kez == 2); C("Tiklandi"); S("cift", false); }
    static void Pozla(Hal h, double g, string ad){ S("aci", 0.0); S("hal", h); S("kare", -1); S("gecen", g); C("Poz"); Cek(ad); }

    [STAThread] public static void Main(string[] a)
    {
        dir = a[0];
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Tiktik.DenemeBos = 0;
        Simgeler.Deneme = new List<Rect>{ new Rect(400, 300, 48, 48) };
        DateTime an = new DateTime(2027, 1, 5, 14, 0, 0);
        Tiktik.DenemeSaati = () => an;
        string veri = Path.Combine(dir, "veri");
        Directory.CreateDirectory(veri);
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"kiyafet\":\"yok\",\"tiktikRengi\":\"lila\",\"karakter\":\"kulakli\"}");
        var w = new Widget(veri);
        w.Goster();
        t = (Tiktik)WG(w, "tiktik");
        var ay = w.Ayar;
        try{ Calis(w, ay, d => an = an.AddSeconds(d)); }
        catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static void Calis(Widget w, Ayar ay, Action<double> gec)
    {
        De("eski ayar dosyasinda 25/5 ve ses acik", ay.odakDk == 25 && ay.molaDk == 5 && ay.odakSes);
        De("menude yalniz Odak, uzun mola 15", Menu(w).StartsWith("Odak|") && !Menu(w).Contains("bırak") && ay.uzunMolaDk == 15);

        // Klasörün üstünde başlatılınca iner, masayı yerde kurar
        S("x", 424.0); S("y", 303.0);
        S("yerde", false); C("Dus");
        Olana(() => (bool)G("yerde"), 3);
        object yer = G("ustunde");
        De("deneme: klasorun ustunde", (int)yer.GetType().GetField("Tur").GetValue(yer) == 2);
        t.OdakBaslat();
        De("iyi dilek", Yazi == "Kolay gelsin!");
        De("yere iner, masaya oturur", Olana(() => H == Hal.Odak, 9));
        yer = G("ustunde");
        De("masa klasorun ustunde degil", (int)yer.GetType().GetField("Tur").GetValue(yer) != 2);
        De("sure gorunur", Olana(() => Yazi == "25:00", 4));
        De("menude birak var, sure yazisi buyuk", Menu(w).Contains("Odağı bırak") && ((TextBlock)G("yazi")).FontSize == 16);
        gec(50); Bekle(1.2);
        De("sure azalir", Yazi == "24:10");
        Cek("odak");
        Tiktik.DenemeBos = 900; Bekle(1); De("klavyeye dokunmadan calisirken uyumaz", H == Hal.Odak); Tiktik.DenemeBos = 0;
        C("MuzikVar"); De("muzik calinca masada kalir", H == Hal.Odak); S("muzik", false);

        t.OdakDuraklat(); gec(600); Bekle(1.2);
        De("ara verince sure durur, masadan kalkar", t.OdakDurdu && t.OdakKalan == 24*60+10 && H != Hal.Odak && Olana(() => Yazi == "Ara 24:10", 3)); Cek("ara");
        C("Basla", Hal.Dur, 1.0); De("aradayken masaya donmez", H != Hal.Odak);
        t.OdakDuraklat(); De("surdurunce masasina doner", !t.OdakDurdu && Olana(() => H == Hal.Odak && Yazi == "24:10", 9));
        t.Kutla(false); De("ise tik atinca kutlar", H == Hal.Kutla);
        De("sonra masasina doner", Olana(() => H == Hal.Odak, 4));
        Tik(2); De("cift tikta sevilir", H == Hal.Sevil);
        De("sevilince de doner", Olana(() => H == Hal.Odak, 5));
        S("x", 700.0); S("y", 200.0); S("vx", 900.0); C("Dus");
        De("firlatilinca duser, masasina doner", H == Hal.Havada && Olana(() => H == Hal.Odak, 9));
        foreach(int px in new[]{ 2341, 1700 }) // panelin yerinde ve dışında
        {
            S("x", (double)px); S("vx", 0.0); C("Dus");
            Olana(() => H == Hal.Odak, 4);
            bool gezdi = false; Func<bool> masada = () => { gezdi |= H != Hal.Odak && H != Hal.Havada; return false; };
            w.PanelDegistir(); Olana(masada, 1.5); w.PanelDegistir(); Olana(masada, 1.5);
            De("panel acilip kapaninca masasindan ayrilmaz "+px, !gezdi && H == Hal.Odak && Yazi == "24:10");
        }
        S("x", ((Rect)G("alan")).Left+26); C("OdagaGec");
        De("kenarda masa ekrandan tasmaz", D("x")-33 >= ((Rect)G("alan")).Left);

        gec(24*60+10); Tiktik.DenemeTamEkran = true; Bekle(2.5);
        De("tam ekranda bekler, one cikmaz", t.Odak == Tiktik.Asama.Calisma && !(bool)G("ustte") && (bool)G("sesVerildi"));
        Tiktik.DenemeTamEkran = false; Tiktik.DenemeBos = 900;
        De("sure bitince haber verir", Olana(() => Yazi == "Mola zamanı!", 3) && H == Hal.Kutla && (bool)G("ustte") && t.Odak == Tiktik.Asama.Mola);
        Bekle(0.3); Cek("sure bitti"); De("haber verirken uyumaz", H != Hal.Uyu); Tiktik.DenemeBos = 0;
        De("tur ve dakika kayda gecti", t.Tur == 1 && w.OdakKaydi.Al(Widget.Bugun())[0] == 1 && w.OdakKaydi.Al(Widget.Bugun())[1] == 25 && new OdakKaydi(w.Klasor).Al(Widget.Bugun())[1] == 25);
        De("menude molayi gec", Menu(w).Contains("Molayı geç") && Menu(w).Contains("Odağı bırak"));
        S("yaziBitis", 0.01); S("haberBitis", 0.01);
        De("mola suresi gorunur", Olana(() => Yazi == "5:00", 10));
        De("sonra pencerelerin arkasina doner", Olana(() => !(bool)G("ustte"), 5));
        bool cay = false, top = false;
        for(int i = 0; i<300 && !(cay && top); i++){ C("Sec"); cay |= H == Hal.Cay; top |= H == Hal.Top; if (!(bool)G("yerde") || H == Hal.Yuru){ S("yerde", true); C("Basla", Hal.Dur, 2.0); } }
        De("molada cay icer ve top oynar", cay && top);
        C("Basla", Hal.Top, 3.0); Bekle(1); De("top yerinde", H == Hal.Top);
        gec(5*60);
        De("mola biter, tiklamayi bekler", Olana(() => Yazi.StartsWith("Mola bitti!"), 2) && t.Odak == Tiktik.Asama.Bekleme);
        Cek("mola bitti");
        var panel = w.PanelYeri;
        Tik(1); Bekle(0.5);
        De("tiklayinca yeni tur baslar, panel acilmaz", t.Odak == Tiktik.Asama.Calisma && w.PanelYeri == panel);
        gec(25*60); Olana(() => t.Odak == Tiktik.Asama.Mola, 2); gec(5*60); Olana(() => t.Odak == Tiktik.Asama.Bekleme, 2); gec(61);
        De("tiklanmazsa kendisi biter", Olana(() => t.Odak == Tiktik.Asama.Yok, 2) && Yazi == "" && t.Tur == 2);
        t.OdakBaslat(); De("hemen donunce turlar surer", t.Tur == 2); gec(25*60); Olana(() => t.Odak == Tiktik.Asama.Mola, 2); t.OdakBaslat(); gec(25*60);
        De("dorduncu turdan sonra uzun mola", Olana(() => t.Odak == Tiktik.Asama.Mola, 2) && t.Tur == 4 && t.OdakKalan > 14*60 && Yazi == "Uzun mola zamanı!");
        t.OdakBaslat(); De("uzun moladan sonra turlar bastan", t.Tur == 0); gec(90); t.OdakBirak(); De("yarida birakinca calisilan dakika yazilir", w.OdakKaydi.Al(Widget.Bugun())[0] == 4 && w.OdakKaydi.Al(Widget.Bugun())[1] == 101);
        t.OdakBaslat(); gec(25*60); Olana(() => t.Odak == Tiktik.Asama.Mola, 2); gec(5*60); Olana(() => t.Odak == Tiktik.Asama.Bekleme, 2); gec(61); Olana(() => t.Odak == Tiktik.Asama.Yok, 2); gec(7200); t.OdakBaslat(); De("iki saat sonra turlar bastan", t.Tur == 0); t.OdakBirak();
        t.OdakBaslat(); Olana(() => H == Hal.Odak, 9); Sec(w, "Odağı bırak");
        De("birakinca normale doner", t.Odak == Tiktik.Asama.Yok && H != Hal.Odak && Yazi == "");
        S("haberBitis", 0.01); De("saat durur", Olana(() => !((DispatcherTimer)G("odakSaat")).IsEnabled, 4));
        ay.odakDk = 0; t.OdakBaslat(); S("yaziBitis", 0.0); C("OdakYaz"); De("bozuk ayarda en az bir dakika", Yazi == "1:00"); ay.odakDk = 45;
        t.OdakBaslat(); S("yaziBitis", 0.0); C("OdakYaz"); De("secilen sure kullanilir", Yazi == "45:00");
        Dil.Kur("en"); De("Ingilizce menu", Menu(w).Contains("Stop focusing")); t.OdakBirak(); De("Ingilizce baslat", Menu(w).StartsWith("Focus|")); Dil.Kur("tr");

        var z = typeof(Zil).GetMethod("Uret", F).Invoke(null, null) as byte[];
        int enYuksek = 0; for(int i = 44; i+1<z.Length; i += 2) enYuksek = Math.Max(enYuksek, Math.Abs((int)BitConverter.ToInt16(z, i)));
        De("zil duyulur, bozulmaz ("+enYuksek+")", enYuksek > 2500 && enYuksek < 12000 && BitConverter.ToInt32(z, 4) == z.Length-8 && BitConverter.ToInt32(z, 40) == z.Length-44);
        new System.Media.SoundPlayer(new MemoryStream(z)).Load();

        ((DispatcherTimer)G("odakSaat")).Stop(); ((DispatcherTimer)G("kalp")).Stop(); Kare.Cikar((Action)Delegate.CreateDelegate(typeof(Action), t, "Tik"));
        ((Border)G("balonYazi")).Visibility = Visibility.Collapsed;
        S("yon", 1);
        Pozla(Hal.Odak, 0.1, "yazar 1"); Pozla(Hal.Odak, 0.4, "yazar 2"); Pozla(Hal.Odak, 9.5, "dusunur");
        Pozla(Hal.Cay, 0.1, "cay 1"); Pozla(Hal.Cay, 0.7, "cay 2"); Pozla(Hal.Top, 0.01, "top altta"); Pozla(Hal.Top, 0.45, "top ustte");
        Sayfa("odak.png", 5);
        foreach(var k in Kiyafet.Hepsi){ ay.kiyafet = k.Ad; t.Giyin(); Pozla(Hal.Odak, 0.1, k.Ad); }

        Sayfa("kiyafetler.png", 5);
        foreach(var k in Kiyafet.Hepsi){ ay.kiyafet = k.Ad; t.Giyin(); Pozla(Hal.Top, 0.01, k.Ad); }
        Sayfa("toplar.png", 5);
        De("resimler", true);
    }
}
