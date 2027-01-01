// Bahçeyle açılan kostümler: bitki sayısı, gardıroptaki raf, haber balonu, giyme, sürprize katılma.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public static class KostumTesti
{
    const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    static object G(object o, string n){ for(var t = o.GetType(); t != null; t = t.BaseType){ var f = t.GetField(n, F); if(f != null) return f.GetValue(o); } throw new Exception(n); }
    static object C(object o, string n, params object[] a){ return o.GetType().GetMethod(n, F).Invoke(o, a); }
    static void De(string ad, bool ok){ Console.WriteLine((ok ? "gecti  " : "KALDI  ")+ad); }
    static void Bekle(double sn)
    {
        var f = new DispatcherFrame(); var z = new DispatcherTimer{ Interval = TimeSpan.FromSeconds(sn) };
        z.Tick += delegate{ z.Stop(); f.Continue = false; }; z.Start(); Dispatcher.PushFrame(f);
    }
    static IEnumerable<T> Bul<T>(DependencyObject o) where T:class
    {
        if(o is T) yield return o as T;
        for(int i = 0; i<VisualTreeHelper.GetChildrenCount(o); i++) foreach(var x in Bul<T>(VisualTreeHelper.GetChild(o, i))) yield return x;
    }
    static string Ad(DependencyObject b){ string s = AutomationProperties.GetName(b); return s != "" ? s : b is ContentControl ? ((ContentControl)b).Content as string ?? "" : ""; }
    static ButtonBase Dugme(Window p, string ad){ return Bul<ButtonBase>((Visual)p.Content).FirstOrDefault(b => b.IsVisible && Ad(b) == ad); }
    static void Bas(Window p, string ad)
    {
        var d = Dugme(p, ad); if(d == null) throw new Exception("dugme yok: "+ad+" / "+string.Join(", ", Bul<ButtonBase>((Visual)p.Content).Where(b => b.IsVisible).Select(b => Ad(b))));
        if(d is ToggleButton) ((ToggleButton)d).IsChecked = ((ToggleButton)d).IsChecked != true; else d.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Bekle(0.12);
    }
    static string Yazilar(Window p){ return string.Join("|", Bul<TextBlock>((Visual)p.Content).Where(t => t.IsVisible).Select(t => t.Text)); }
    static void Tus(UIElement e, Key k){ e.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(e), 0, k){ RoutedEvent = Keyboard.PreviewKeyDownEvent }); Bekle(0.1); }
    static string dir; static List<KeyValuePair<string, BitmapSource>> kareler = new List<KeyValuePair<string, BitmapSource>>();
    static void Cek(Window w, string ad)
    {
        Bekle(0.3); w.UpdateLayout();
        var r = new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth*1.5), (int)Math.Ceiling(w.ActualHeight*1.5), 144, 144, PixelFormats.Pbgra32);
        r.Render((Visual)w.Content); r.Freeze(); kareler.Add(new KeyValuePair<string, BitmapSource>(ad, r));
    }
    static void Sayfa(string dosya, int sut)
    {
        double en = kareler.Max(k => k.Value.Width), boy = kareler.Max(k => k.Value.Height)+22; int sat = (kareler.Count+sut-1)/sut;
        var v = new DrawingVisual();
        using(var d = v.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 95, 110)), null, new Rect(0, 0, sut*en, sat*boy));
            for(int i = 0; i<kareler.Count; i++)
            {
                var k = kareler[i].Value; double x = i%sut*en, y = i/sut*boy;
                d.DrawImage(k, new Rect(x, y+20, k.Width, k.Height));
                d.DrawText(new FormattedText(kareler[i].Key, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 13, Brushes.White), new Point(x+16, y+4));
            }
        }
        var r = new RenderTargetBitmap((int)(sut*en*1.5), (int)(sat*boy*1.5), 144, 144, PixelFormats.Pbgra32); r.Render(v);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using(var f = File.Create(Path.Combine(dir, dosya))) e.Save(f);
        kareler.Clear();
    }
    static DateTime an = new DateTime(2027, 2, 15, 14, 0, 0);
    [STAThread] public static void Main(string[] a)
    {
        dir = a[0]; RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application(); app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml"); app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true; Tiktik.DenemeBos = 0; Simgeler.Deneme = new List<Rect>(); Tiktik.DenemeSaati = () => an;
        try{ Calis(); }catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static Widget w; static Tiktik t; static string dosya;
    static Hal H{ get{ return (Hal)G(t, "hal"); } }
    static Window Balon{ get{ return (Window)G(t, "kostumBalonu"); } }
    static bool Olana(Func<bool> k, double sn){ for(double i = 0; i<sn && !k(); i += 0.1) Bekle(0.1); return k(); }
    static void Saat(int s, int d, int sn = 0){ an = new DateTime(an.Year, an.Month, an.Day, s, d, sn); C(w, "DakikaBak"); }
    static void Yere(){ var al = (Rect)G(t, "alan"); foreach(var k in new object[][]{ new object[]{ "x", 600.0 }, new object[]{ "y", al.Bottom } }) typeof(Tiktik).GetField((string)k[0], F).SetValue(t, k[1]); C(t, "Oturt", C(t, "YerBul")); C(t, "Basla", Hal.Dur, 30.0); }
    static void Sahne(string ad)
    {
        Bekle(0.3); var b = Balon; var tp = (Window)G(t, "pencere"); b.UpdateLayout();
        double sol = Math.Min(tp.Left, b.Left), ust = Math.Min(tp.Top, b.Top), en = 300, boy = tp.Top+tp.Height-ust;
        var v = new DrawingVisual();
        using(var d = v.RenderOpen()) foreach(var x in new[]{ tp, b })
        {
            var r = new RenderTargetBitmap((int)(x.ActualWidth*1.5), (int)(x.ActualHeight*1.5), 144, 144, PixelFormats.Pbgra32); r.Render((Visual)x.Content);
            d.DrawImage(r, new Rect(x.Left-sol+20, x.Top-ust, r.Width, r.Height));
        }
        var s = new RenderTargetBitmap((int)(en*1.5), (int)(boy*1.5), 144, 144, PixelFormats.Pbgra32); s.Render(v); s.Freeze(); kareler.Add(new KeyValuePair<string, BitmapSource>(ad, s));
    }


    static string Giydigi{ get{ return ((Kiyafet)G(t, "giydigi")).Ad; } }
    static SortedDictionary<string, Bahce.Gun> Gunler{ get{ return (SortedDictionary<string, Bahce.Gun>)G(w.Bahcesi, "gunler"); } }
    /// Dünden geriye toplam n bitki; bugün boş kalır.
    static void Bitki(int n){ Gunler.Clear(); for(int i = 1; i <= n; i++) Gunler[Widget.Anahtar(an.Date.AddDays(-i))] = new Bahce.Gun{ Biten = 1, Toplam = 3, Asama = 1+i%3 }; }

    static void Calis()
    {
        string veri = Path.Combine(dir, "veri"), ayarYolu = Path.Combine(veri, "ayarlar.json"); Directory.CreateDirectory(veri); dosya = Path.Combine(veri, "gorevler.json");
        File.WriteAllText(ayarYolu, "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"Bere\",\"karakter\":\"kulakli\",\"dolassin\":false,\"sonKart\":\"2027-02-08\"}");
        File.WriteAllText(dosya, "{\"gorevler\":[" + string.Join(",", Enumerable.Range(1, 3).Select(i => "{\"id\":\"i"+i+"\",\"metin\":\"is"+i+"\",\"tekrar\":\"yok\",\"tarih\":\"2027-02-15\"}")) + "]}");
        File.WriteAllText(Path.Combine(veri, "bahce.json"), "{\"2027-02-08\":[0,3,0]," + string.Join(",", Enumerable.Range(9, 6).Select(i => "\"2027-02-"+i.ToString("00")+"\":[1,3,1]")) + "}");

        // Tanım
        var yeniler = Kiyafet.Hepsi.Where(k => k.Bitki > 0).ToList();
        De("sekiz kostum, azdan coga", string.Join(",", yeniler.Select(k => k.Bitki)) == "3,7,14,21,30,45,60,90" && Kiyafet.Hepsi.Count(k => k.Bitki == 0) == 13);
        Dil.Kur("en"); De("hepsinin Ingilizce adi var", Kiyafet.Hepsi.All(k => k.Gorunen.Length > 2) && yeniler[0].Gorunen == "Ladybug" && yeniler[7].Gorunen == "Cherry tree"); Dil.Kur("tr");
        De("satirlar esit, kafaya oturur", yeniler.All(k => k.Satirlar.All(r => r.Length == k.Satirlar[0].Length) && k.Y+k.Satirlar.Length == 0 && k.Y >= -6 && k.X >= 0 && k.X+k.Satirlar[0].Length <= 16));

        // Açılışta: önceden birikmiş bitkiler
        w = new Widget(veri); w.Goster(); t = w.Maskot; var p = (Window)G(w, "pencere"); var ay = w.Ayar;
        De("toprak gun bitki sayilmaz", w.Bahcesi.Sayi() == 6 && w.Bahcesi.Sayi(new DateTime(2027, 2, 11)) == 2);
        De("acilista birikmis kostumu soyler", Olana(() => Balon != null && H == Hal.Kostum, 8) && Yazilar(Balon) == "Yeni kostüm!|Uğur böceği|Giy|Sonra"); De("denemek icin giyer, secim degismez", Giydigi == "Uğur böceği" && ay.kiyafet == "Bere"); Sahne("ugur bocegi");
        De("ayara yazar", File.ReadAllText(ayarYolu).Contains("\"kostumBitki\":3"));
        Bas(Balon, "Sonra"); De("sonra: eski kiyafetine doner", Balon == null && Giydigi == "Bere" && ay.kiyafet == "Bere" && H != Hal.Kostum && !(bool)G(t, "ustte")); C(w, "DakikaBak"); Yere(); Bekle(0.3); De("bir daha soylemez", Balon == null && H == Hal.Dur);

        // İşe tik: önce sevinir ve sular, sonra kostüm
        Bas(p, "is1"); De("once sevinir", H == Hal.Kutla && Balon == null); De("sulamadan sonra kostum", Olana(() => H == Hal.Sula, 3) && Balon == null && Olana(() => H == Hal.Kostum && Balon != null, 6) && Yazilar(Balon).Contains("Mantar şapkası")); Sahne("mantar");
        C(t, "Tut"); De("tutunca balon kapanir, kiyafeti doner", Balon == null && H == Hal.Tutulu && Giydigi == "Bere"); typeof(Tiktik).GetField("basili", F).SetValue(t, false); C(t, "Firlat"); De("inince yine gosterir", Olana(() => H == Hal.Kostum && Balon != null, 10) && Giydigi == "Mantar şapkası");
        Tiktik.DenemeTamEkran = true; De("tam ekranda cekilir", Olana(() => Balon == null && H != Hal.Kostum, 2) && !(bool)G(t, "ustte")); Tiktik.DenemeTamEkran = false; De("cikinca doner", Olana(() => H == Hal.Kostum && Balon != null, 9));
        C(t, "Sakla", true); De("hizli eklemede gizlenir", Balon == null); Bekle(0.6); De("gizliyken acilmaz", Balon == null); C(t, "Sakla", false); De("sonra geri gelir", Olana(() => Balon != null, 2));
        Bas(p, "is1"); De("tik geri alininca balon kalir, kostum acik kalir", Balon != null && w.Bahcesi.Sayi() == 6 && w.KostumAcik(yeniler[1]));
        Bas(Balon, "Giy"); De("giy: ustunde kalir, sevinir", Giydigi == "Mantar şapkası" && ay.kiyafet == "Mantar şapkası" && Balon == null && H == Hal.Sevil && File.ReadAllText(ayarYolu).Contains("Mantar"));
        Yere(); Bas(p, "is1"); Yere(); Bekle(0.3); De("yeniden tikleyince ikinci kez soylemez", Balon == null && H != Hal.Kostum);

        // Gardırop
        Bitki(9); C(w, "GardiropAc"); Bekle(0.4); var gp = (Window)G(G(w, "gardirop"), "pencere");
        Func<int> sec = () => Bul<RadioButton>((Visual)gp.Content).Count();
        De("rafta ikisi acik, gerisi golge", sec() == 17 && Yazilar(gp).Contains("Bahçenden") && Yazilar(gp).Contains("|9 bitki|") | Yazilar(gp).Contains("9 bitki|Bahçenden") && Yazilar(gp).Contains("5 bitki sonra Hasır şapka. İş bitirdiğin her gün bir bitki çıkar.") && Yazilar(gp).Contains("14 bitki|21 bitki|30 bitki|45 bitki|60 bitki|90 bitki"));
        De("giydigi kostum secili", ((RadioButton)Dugme(gp, "Mantar şapkası")).IsChecked == true); De("yedi yuz pikselden kisa", gp.ActualHeight < 728); Console.WriteLine("boy "+gp.ActualHeight); Cek(gp, "koyu, 9 bitki");
        ay.dil = "en"; ay.gorunum = "acik"; w.RenkleriKur(); w.DilDegisti(); Bekle(0.3); De("Ingilizce golgeler", Yazilar(gp).Contains("Straw hat in 4 plants.") && Yazilar(gp).Contains("14 plants|21 plants")); Cek(gp, "acik, 9 bitki"); ay.dil = "tr"; ay.gorunum = "koyu"; w.RenkleriKur(); w.DilDegisti(); Bekle(0.3);
        ((RadioButton)Dugme(gp, "Uğur böceği")).IsChecked = true; Bekle(0.1); De("raftan giyilir", Giydigi == "Uğur böceği");

        // Birden çok kostüm; pencere açıkken sayı artar
        Yere(); Bitki(30); C(w, "KostumBak"); De("gardirop kendini yeniler", sec() == 20 && Yazilar(gp).Contains("15 bitki sonra Kuş yuvası")); Yere();
        De("uc kostumu birden soyler", Olana(() => Balon != null, 4) && Yazilar(Balon) == "3 yeni kostüm!|Gardırobunda duruyor|Gardırobu aç|Sonra" && Giydigi == "Papatya tacı"); Sahne("uc kostum"); gp.Close(); Bekle(0.1);
        Bas(Balon, "Gardırobu aç"); De("gardirop acilir, secim degismez", G(w, "gardirop") != null && Balon == null && Giydigi == "Uğur böceği"); gp = (Window)G(G(w, "gardirop"), "pencere");

        // Zil araya girer, odakta bekler, ilgilenilmezse kalkar
        Bitki(45); C(w, "KostumBak"); Yere(); De("kus yuvasi", Olana(() => Balon != null, 4) && Giydigi == "Kuş yuvası"); w.YeniIs("Çay 14:30", "bugun"); Saat(14, 30);
        De("zil calinca kostum cekilir", Olana(() => H == Hal.Hatirlat && G(t, "zilBalonu") != null, 3) && Balon == null && Giydigi == "Uğur böceği" && (bool)G(t, "ustte")); C(w, "ZilTamam"); De("zilden sonra doner", Olana(() => H == Hal.Kostum && Balon != null, 5));
        t.OdakBaslat(); De("odak baslayinca cekilir", Olana(() => H == Hal.Odak, 3) && Balon == null && Giydigi == "Uğur böceği"); t.OdakBirak(); De("odaktan sonra doner", Olana(() => H == Hal.Kostum && Balon != null, 6));
        typeof(Tiktik).GetField("kostumKalan", F).SetValue(t, 0.2); De("ilgilenilmezse kalkar, kostum acik", Olana(() => Balon == null && H != Hal.Kostum, 3) && w.KostumAcik(yeniler[5]) && ((System.Collections.ICollection)G(t, "yeniKostum")).Count == 0);

        // Hepsi açık, İngilizce, açık tema
        ay.dil = "en"; ay.gorunum = "acik"; w.RenkleriKur(); w.DilDegisti(); Bitki(60); C(w, "KostumBak"); Bekle(0.3); De("Ingilizce raf", Yazilar(gp).Contains("From your garden") && Yazilar(gp).Contains("Cherry tree in 30 plants. Every day you finish a task grows one.")); Cek(gp, "acik, Ingilizce"); Yere(); De("Ingilizce balon", Olana(() => Balon != null, 4) && Yazilar(Balon) == "New outfit!|Pumpkin|Wear it|Later"); Sahne("Ingilizce"); Bas(Balon, "Later");
        ay.dil = "tr"; w.DilDegisti(); Bitki(89); C(w, "KostumBak"); Bekle(0.3); De("son bir bitki", Yazilar(gp).Contains("1 bitki sonra Kiraz ağacı")); Bitki(95); C(w, "KostumBak"); Bekle(0.3); De("hepsi acilinca", sec() == 23 && Yazilar(gp).Contains("Hepsi açıldı, bahçen çok güzel oldu.") && Yazilar(gp).Contains("95 bitki")); Cek(gp, "hepsi acik");
        gp.Close(); Yere(); Olana(() => Balon != null, 4); C(t, "Kapat"); De("kapaninca balon da kapanir", Balon == null);

        // Sürpriz
        var g0 = an.Date; var bah = w.Bahcesi; Bitki(40);
        var gunler = Enumerable.Range(-35, 90).Select(i => g0.AddDays(i)).ToList();
        De("surpriz kapali kostumu vermez", gunler.All(g => Kiyafet.Sec(g, bah).Bitki <= bah.Sayi(g)) && Enumerable.Range(0, 800).All(i => Kiyafet.Sec(g0.AddDays(i)).Bitki == 0)); De("acilan surprize katilir", gunler.Select(g => Kiyafet.Sec(g, bah)).Where(k => k.Bitki > 0).Distinct().Count() == 5);
        De("ayni gun ayni kiyafet: bugunku bitki degistirmez", new Func<bool>(() => { Bitki(2); var once = Kiyafet.Sec(g0, bah); Gunler[Widget.Anahtar(g0)] = new Bahce.Gun{ Biten = 1, Toplam = 1, Asama = 3 }; return Kiyafet.Sec(g0, bah) == once; })());
        var ks = kareler.Where(k => k.Key.Contains("bitki") || k.Key == "hepsi acik" || k.Key == "acik, Ingilizce").ToList(); var bs = kareler.Except(ks).ToList(); kareler = ks; Sayfa("raf.png", 2); kareler = bs; Sayfa("balon.png", 4);
    }
}
