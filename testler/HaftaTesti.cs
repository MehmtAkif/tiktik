// Haftanın kartı: ne zaman gelir, zarfla bekleme, kartın içindekiler, resim kaydetme.
// G: özel alanı okur, S: yazar, C: özel işlevi çağırır, De: sonucu yazar.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public static class HaftaTesti
{
    const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    static Tiktik t;
    static Type T = typeof(Tiktik);
    static object G(string n){ return T.GetField(n, F).GetValue(t); }
    static double D(string n){ return (double)G(n); }
    static void S(string n, object v){ T.GetField(n, F).SetValue(t, v); }
    static object C(string n, params object[] a){ return T.GetMethod(n, F).Invoke(t, a); }
    static string dir;
    static Action<DateTime> kur;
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
        DateTime an = new DateTime(2027, 1, 3, 19, 58, 0);
        Tiktik.DenemeSaati = () => an;
        string veri = Path.Combine(dir, "veri");
        Directory.CreateDirectory(veri);
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"kostumBitki\":99,\"dil\":\"tr\",\"kiyafet\":\"Noel şapkası\",\"tiktikRengi\":\"lila\",\"karakter\":\"kulakli\"}");
        File.WriteAllText(Path.Combine(veri, "gorevler.json"), "{\"gorevler\":[" + string.Join(",", Enumerable.Range(1, 4).Select(i => "{\"metin\":\"is" + i + "\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-03\"}")) + "]}");
        File.WriteAllText(Path.Combine(veri, "bahce.json"), "{\"2026-12-28\":[7,7,3],\"2026-12-29\":[3,6,2],\"2026-12-30\":[0,5,0],\"2026-12-31\":[6,9,2],\"2027-01-01\":[3,6,2],\"2027-01-02\":[5,5,3],\"2027-01-03\":[0,4,0]}");
        var w = new Widget(veri);
        w.Goster();
        t = (Tiktik)WG(w, "tiktik");
        var ay = w.Ayar;
        kur = d => an = d;
        try{ Calis(w, ay, d => an = an.AddSeconds(d)); }
        catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static object W(Widget w, string ad, params object[] a){ return typeof(Widget).GetMethod(ad, F).Invoke(w, a); }
    static string Menu(Widget w){ return string.Join("|", ((ContextMenu)W(w, "AyarMenusu")).Items.OfType<MenuItem>().Select(m => (string)m.Header)); }
    static object Kart(Widget w){ return WG(w, "haftaKarti"); }
    static T A<T>(object o, string ad){ return (T)o.GetType().GetField(ad, F).GetValue(o); }
    static string KartYazi(Widget w){ return string.Join("|", A<Canvas>(Kart(w), "kart").Children.OfType<TextBlock>().Select(b => b.Text)); }
    static void Yere(double x){ var al = (Rect)G("alan"); S("x", x); S("y", al.Bottom); C("Oturt", C("YerBul")); C("Basla", Hal.Dur, 0.1); }
    static void KartCek(Widget w, string dosya)
    {
        var k = (FrameworkElement)A<Window>(Kart(w), "pencere").Content; k.UpdateLayout();
        var v = new DrawingVisual(); using(var d = v.RenderOpen()) { d.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 95, 110)), null, new Rect(0, 0, 482, 416)); }
        var r = new RenderTargetBitmap(482, 416, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Render(k);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using(var f = File.Create(Path.Combine(dir, dosya))) e.Save(f);
    }
    static Bahce.Gun B(int b, int t){ return new Bahce.Gun{ Biten = b, Toplam = t, Asama = Bahce.Asama(b, t) }; }

    static void Calis(Widget w, Ayar ay, Action<double> gec)
    {
        Func<string, DateTime> gn = s => DateTime.ParseExact(s, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        Func<string, string> hf = s => Widget.Anahtar(HaftaKarti.Hafta(gn(s)));
        De("hangi hafta", hf("2027-01-03 19:59") == "2026-12-21" && hf("2027-01-03 20:00") == "2026-12-28" && hf("2027-01-04 00:00") == "2026-12-28" && hf("2027-01-10 12:00") == "2026-12-28" && hf("2027-01-10 20:00") == "2027-01-04");
        var b = (Bahce)WG(w, "bahce"); Tiktik.DenemeBos = 0;

        Yere(600); W(w, "DakikaBak"); De("pazar 20:00'den once zarf yok, menude yalniz Haftam", !t.ZarfVar && Menu(w).Contains("Haftalık takvim|Haftam|Bahçe"));
        kur(gn("2027-01-03 20:00")); W(w, "DakikaBak");
        De("20:00'de zarf gelir", t.ZarfVar && Olana(() => H == Hal.Zarf, 12)); De("yazisi", Yazi == "Haftan hazır!");
        De("pazar aksami Haftam ile ayni kart, menude iki kez yazmaz", Menu(w).Contains("Haftalık takvim|Haftam|Bahçe"));
        De("kart kendiliginden acilmaz", Kart(w) == null);
        Cek("zarf"); S("yon", -(int)G("yon")); S("gecen", 0.5); C("Poz"); Cek("zarf, obur yon");

        // Araya girenler
        t.Kutla(false); De("kutlarken yazi kalkar", H == Hal.Kutla); Bekle(0.3); De("yazi kalkti", Yazi == ""); De("sonra zarfa doner", Olana(() => H == Hal.Zarf && Yazi == "Haftan hazır!", 4));
        t.Kutla(true); Bekle(0.3); De("Hepsi bitti yazisi silinmez", Yazi == "Hepsi bitti!"); Olana(() => H == Hal.Zarf, 5);
        C("Tut"); Bekle(0.2); De("tutunca yazi kalkar", Yazi == ""); S("basili", false); C("Firlat"); De("firlatilinca yine zarfla bekler", Olana(() => H == Hal.Zarf, 12));
        t.OdakBaslat(); Olana(() => H == Hal.Odak, 3); De("odakta zarf bekler", H == Hal.Odak && t.ZarfVar && Yazi != "Haftan hazır!"); t.OdakBirak(); De("odaktan sonra gelir", Olana(() => H == Hal.Zarf, 4));
        var al = (Rect)G("alan"); t.ZarfBirak(); t.ZarfGetir(); S("yon", -1); Yere(al.Left+30); De("sol kenarda saga uzatir", Olana(() => H == Hal.Zarf, 3) && (int)G("yon") == 1);
        double kalan = D("zarfKalan"); Tiktik.DenemeBos = 60; Bekle(1); De("basinda kimse yokken sure islemez", D("zarfKalan") > kalan-0.3); Tiktik.DenemeBos = 0; Bekle(1); De("basindayken isler", D("zarfKalan") < kalan-0.5);

        // Tıklayınca
        S("cift", false); C("Tiklandi"); Bekle(0.3);
        De("tiklayinca kart acilir", Kart(w) != null && !t.ZarfVar && H != Hal.Zarf && ay.sonKart == "2026-12-28");
        De("yazisi da kalkar", Yazi == "");
        De("ayar dosyasina yazilir", File.ReadAllText(Path.Combine(dir, "veri", "ayarlar.json")).Contains("\"sonKart\":\"2026-12-28\""));
        W(w, "DakikaBak"); De("ayni hafta ikinci kez gelmez", !t.ZarfVar);
        string y = KartYazi(w); Console.WriteLine(y);
        De("kart yazilari", y.Contains("Bu hafta|24 iş bitirdin!|En iyi günün pazartesiydi.|2 ağaç, 3 çiçek.") && y.Contains("Pzt|7/7|Sal|3/6") && y.Contains("|3|OCAK"));
        De("odaksiz haftada odak satiri yok", !y.Contains("odaklandın")); w.OdakKaydi.Ekle(new DateTime(2026, 12, 28), 4, 100); w.OdakKaydi.Ekle(new DateTime(2027, 1, 3), 12, 300); w.OdakKaydi.Ekle(new DateTime(2027, 1, 4), 9, 999); ((HaftaKarti)Kart(w)).Ciz(); De("haftanin odagi kartta", KartYazi(w).Contains("3 çiçek.|6 saat 40 dakika odaklandın."));
        KartCek(w, "kart-1.png");
        var g = w.Gorevler.First(q => q.metin == "is1"); w.Degistir(g.id, q => q.bitenler.Add("2027-01-03")); W(w, "Say", false);
        De("acikken is bitince guncellenir", KartYazi(w).Contains("25 iş bitirdin!") && KartYazi(w).Contains("1 filiz."));

        // Resim
        string png = Path.Combine(dir, "kaydedilen.png");
        De("resim kaydedilir", (bool)Kart(w).GetType().GetMethod("Kaydet", F).Invoke(Kart(w), new object[]{ png }));
        var bmp = new BitmapImage(); bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(png); bmp.EndInit(); De("resim boyu 900x768", bmp.PixelWidth == 900 && bmp.PixelHeight == 768);
        var fb = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
        Func<int, int, string> renk = (x, y0) => { var q = new byte[4]; fb.CopyPixels(new Int32Rect(x, y0, 1, 1), q, 4, 0); return q[2].ToString("X2")+q[1].ToString("X2")+q[0].ToString("X2")+(q[3] == 255 ? "" : " saydam"); };
        string rk = string.Join(",", new[]{ renk(30, 700), renk(60, 300), renk(700, 440), renk(2*(24+121*3), 2*(24+36*3)) });
        De("resmin ici dolu: kagit, kar, pul, Tiktik: "+rk, rk == "F6F0E1,E9F0F6,FFFFFF,A99BE0" || rk == "F6F0E1,D3DFEA,FFFFFF,A99BE0");
        De("yazilamayan yer hata vermez", !(bool)Kart(w).GetType().GetMethod("Kaydet", F).Invoke(Kart(w), new object[]{ Path.Combine(dir, "yok", "a.png") }));
        A<Window>(Kart(w), "pencere").Close(); De("kapanir", Kart(w) == null);

        // Menüden, ertesi hafta içinde
        kur(gn("2027-01-06 10:00")); W(w, "DakikaBak"); De("hafta icinde yine gelmez", !t.ZarfVar);
        W(w, "KartAc"); De("menuden acilir: Gecen hafta", KartYazi(w).Contains("Geçen hafta|25 iş")); A<Window>(Kart(w), "pencere").Close();
        ay.sonKart = ""; Yere(600); W(w, "DakikaBak"); De("kapaliyken gecen pazar: sonraki acilista gelir", t.ZarfVar);
        Olana(() => H == Hal.Zarf, 3); S("zarfKalan", 0.2); De("tiklanmazsa birakir, menude kalir", Olana(() => !t.ZarfVar && H != Hal.Zarf, 3) && Menu(w).Contains("|Haftam|Geçen haftam|")); W(w, "DakikaBak"); De("yeniden getirmez", !t.ZarfVar);

        // Az işli ve boş hafta
        var gunler = (SortedDictionary<string, Bahce.Gun>)typeof(Bahce).GetField("gunler", F).GetValue(b);
        Action<string, int[][]> doldur = (p, l) => { var d0 = gn(p+" 00:00"); for(int i = 0; i<7; i++) if(l[i] != null) gunler[Widget.Anahtar(d0.AddDays(i))] = B(l[i][0], l[i][1]); };
        Func<int, int, int[]> c = (p, q) => new[]{ p, q };
        doldur("2027-01-11", new[]{ c(0,6), c(1,6), c(0,7), c(2,7), c(0,5), c(0,0), c(1,5) }); kur(gn("2027-01-17 21:00")); W(w, "KartAc");
        De("az isli hafta azarlamaz: "+KartYazi(w), KartYazi(w).Contains("4 iş bitirdin!|3 filiz büyüdü.|Yeni hafta, yeni toprak.") && KartYazi(w).Contains("Cmt|–")); KartCek(w, "kart-2.png"); A<Window>(Kart(w), "pencere").Close();
        doldur("2027-02-01", new[]{ c(0,6), c(0,6), c(0,7), c(0,7), c(0,5), c(0,5), c(0,5) }); kur(gn("2027-02-07 21:00")); W(w, "DakikaBak");
        De("hic is bitmeyen haftada zarf da kart da yok", !t.ZarfVar && !Menu(w).Contains("Geçen haftam")); W(w, "KartAc"); De("acilmaya calisilsa da acilmaz", Kart(w) == null);
        doldur("2027-10-04", new[]{ null, null, c(6,6), c(1,5), c(4,6), c(3,3), c(4,4) }); kur(gn("2027-10-10 21:00")); ay.kiyafet = "yok"; t.Giyin(); W(w, "KartAc"); De("ilk iki gunu olmayan hafta", KartYazi(w).Contains("çarşambaydı.|3 ağaç, 1 çiçek, 1 filiz.")); KartCek(w, "kart-3.png"); A<Window>(Kart(w), "pencere").Close();
        w.OdakKaydi.Ekle(new DateTime(2027, 6, 30), 30, 22*60+45); doldur("2027-06-28", new[]{ c(5,5), c(3,5), c(6,6), c(1,5), c(4,6), c(8,8), c(4,4) }); kur(gn("2027-07-05 21:00")); Dil.Kur("en"); W(w, "KartAc");
        De("Ingilizce: "+KartYazi(w), KartYazi(w).Contains("Last week|31 tasks done!|Your best day was Saturday.|4 trees, 2 flowers, 1 sprout.") && KartYazi(w).Contains("22 hours 45 minutes of focus.") && Menu(w).Contains("My week|Last week|Garden")); { var ot = A<Canvas>(Kart(w), "kart").Children.OfType<TextBlock>().First(q => q.Text.Contains("focus")); ot.Measure(new Size(999, 99)); De("uzun sure dugmeye degmez", Canvas.GetLeft(ot)+ot.DesiredSize.Width < 450-24-112); } KartCek(w, "kart-4.png"); A<Window>(Kart(w), "pencere").Close();
        Sayfa("zarf.png", 2);
    }
}
