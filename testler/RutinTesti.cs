// Rutin ekleme: listedeki kutu, gün seçimi, var olan işi çevirme, alttaki seçenekler.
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

public static class RutinTesti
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
                d.DrawImage(k, new Rect(x, y+20+(dosya == "rutin.png" ? boy-22-k.Height : 0), k.Width, k.Height));
                d.DrawText(new FormattedText(kareler[i].Key, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 13, Brushes.White), new Point(x+16, y+4));
            }
        }
        var r = new RenderTargetBitmap((int)(sut*en*1.5), (int)(sat*boy*1.5), 144, 144, PixelFormats.Pbgra32); r.Render(v);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using(var f = File.Create(Path.Combine(dir, dosya))) e.Save(f);
        kareler.Clear();
    }
    static DateTime an = new DateTime(2027, 1, 5, 14, 0, 0); // salı
    [STAThread] public static void Main(string[] a)
    {
        dir = a[0]; RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application(); app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml"); app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true; Tiktik.DenemeBos = 0; Simgeler.Deneme = new List<Rect>(); Tiktik.DenemeSaati = () => an;
        try{ Calis(); }catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static void Calis()
    {
        string veri = Path.Combine(dir, "veri"); Directory.CreateDirectory(veri); string dosya = Path.Combine(veri, "gorevler.json");
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"yok\",\"karakter\":\"kulakli\",\"dolassin\":false}");
        File.WriteAllText(dosya, "{\"gorevler\":[{\"id\":\"b\",\"metin\":\"Fizik çalış\",\"not\":\"Okul\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"},{\"id\":\"d\",\"metin\":\"Ödevi bitir\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"}]}");
        var w = new Widget(veri); w.Goster(); Bekle(0.6);
        var p = (Window)G(w, "pencere"); var yeni = (TextBox)G(w, "yeni");
        Func<RutinKutusu> rk = () => (RutinKutusu)G(w, "rutin"); Func<TextBox> ry = () => Bul<TextBox>(rk()).First(); Func<Gorev> son = () => w.Gorevler.Last();
        De("rutin yokken de dugme gorunur", Dugme(p, "+ Rutin ekle") != null && Yazilar(p).Contains("Rutin")); Cek(p, "acilis");
        Bas(p, "+ Rutin ekle"); Bekle(0.2); De("kutu acilir, her gun secili, bos eklenmez", rk() != null && (string)Dugme(p, "Her gün").Tag == "secili" && Bul<ToggleButton>(rk()).Count(d => d.IsChecked == true) == 7 && !Dugme(p, "Ekle").IsEnabled && Dugme(p, "+ Rutin ekle") == null); Cek(p, "kutu bos");
        ry().Text = "Kitap oku"; Bas(p, "Ekle"); De("her gun eklenir, kutu kapanir", rk() == null && son().metin == "Kitap oku" && son().tekrar == "hergun" && son().gunler == null && Yazilar(p).Contains("Kitap oku"));
        Bas(p, "+ Rutin ekle"); ry().Text = "Spor yap #Salon"; Bas(p, "Her cumartesi"); De("yanan gune basinca o gun soner", rk().Zaman == "h123457" && Dugme(p, "Her gün").Tag == null); Bas(p, "Her gün"); De("her gun hepsini yeniden yakar", rk().Zaman == "hergun" && Bul<ToggleButton>(rk()).All(d => d.IsChecked == true)); Bas(p, "Her gün"); De("bir daha basinca hepsi soner, gun sectirir", rk().Zaman == "h" && !Dugme(p, "Gün seç").IsEnabled); C(rk(), "Tamamla"); De("gunsuz eklenmez", rk() != null); Bas(p, "Her pazartesi"); Bas(p, "Her salı"); Bas(p, "Her cuma"); De("gun secince her gun kalkar", rk().Zaman == "h125" && Dugme(p, "Her gün").Tag == null); Cek(p, "gunler secili");
        File.SetLastWriteTimeUtc(dosya, DateTime.UtcNow.AddSeconds(5)); Bekle(0.6); w.Ciz(); Bekle(0.2); De("liste yenilenince yazdigi durur", rk() != null && ry().Text == "Spor yap #Salon" && rk().Zaman == "h125");
        Tus(ry(), Key.Enter); De("Enter kutuyu kapatir", rk() == null);
        De("secilen gunlere eklenir", son().metin == "Spor yap" && son().not == "Salon" && son().tekrar == "haftalik" && string.Join("", son().gunler) == "125" && Yazilar(p).Contains("Spor yap"));
        Bas(p, "+ Rutin ekle"); ry().Text = "Çöp"; Bas(p, "Her gün"); Bas(p, "Her perşembe"); Bas(p, "Her pazar"); Bas(p, "Ekle"); De("bugun gorunmeyecekse soyler", !Yazilar(p).Contains("Çöp|") && Yazilar(p).Contains("Eklendi: Per, Paz"));
        Bas(p, "+ Rutin ekle"); Bas(p, "Her gün"); foreach(var g in new[]{ "pazartesi", "salı", "çarşamba", "perşembe", "cuma", "cumartesi", "pazar" }) Bas(p, "Her "+g); De("yedi gun de her gun", rk().Zaman == "hergun"); De("yedisi yaninca her gun de yanar", (string)Dugme(p, "Her gün").Tag == "secili"); Bas(p, "Her gün"); De("her gun dugmesi gunleri temizler", !Bul<ToggleButton>(rk()).Any(d => d.IsChecked == true));
        int once = w.Gorevler.Count; Tus(ry(), Key.Escape); De("Esc kapatir, eklemez", rk() == null && w.Gorevler.Count == once);

        Func<string, string> menu = id => string.Join("|", ((ContextMenu)C(w, "IsMenusu", id, new Grid())).Items.OfType<MenuItem>().Select(m => (string)m.Header));
        Action<string, string> sec = (id, ad) => { ((ContextMenu)C(w, "IsMenusu", id, new Grid())).Items.OfType<MenuItem>().First(m => (string)m.Header == ad).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Bekle(0.2); };
        De("is menusu", menu("b") == "Düzenle|Saat ver…|Rutin yap…|Yarına bırak|Sil" && menu(son().id) == "Düzenle|Saat ver…|Günlerini değiştir…|Sil");
        sec("b", "Rutin yap…"); De("yazisi ve notu gelir", ry().Text == "Fizik çalış #Okul"); Cek(p, "is rutin oluyor"); Bas(p, "Her gün"); Bas(p, "Her salı"); Bas(p, "Kaydet");
        var f = w.Gorevler.First(g => g.id == "b"); De("is rutin oldu, cogalmadi", f.tekrar == "haftalik" && f.gunler[0] == 2 && f.not == "Okul" && w.Gorevler.Count == once && File.ReadAllText(dosya).Contains("\"gunler\":[2]"));
        sec("b", "Günlerini değiştir…"); De("gunleri secili gelir", rk().Zaman == "h2"); Bas(p, "Her gün"); Bas(p, "Kaydet"); De("her gune doner", w.Gorevler.First(g => g.id == "b").tekrar == "hergun" && w.Gorevler.First(g => g.id == "b").gunler == null);
        sec("d", "Rutin yap…"); using(File.Open(dosya, FileMode.Open, FileAccess.Read, FileShare.None)) Bas(p, "Kaydet"); De("kaydedilemezse kutu kalir", rk() != null && ry().Text == "Ödevi bitir"); Bas(p, "Vazgeç"); De("vazgec", rk() == null);

        // Alttaki seçenekler
        De("yazmadan secenekler gizli", Dugme(p, "Yarın") == null); double boy = ((Grid)G(w, "panel")).ActualHeight;
        yeni.Text = "Diş randevusu"; Bekle(0.1); De("yazinca acik durur, Bugun secili", (string)Dugme(p, "Bugün").Tag == "secili" && Dugme(p, "Başka gün") != null && Dugme(p, "Rutin") != null); Cek(p, "yazarken");
        Bas(p, "Yarın"); C(w, "Ekle"); De("yarina eklenir, secim bugune doner", son().tarih == "2027-01-06" && (string)G(w, "secim") == "bugun");
        yeni.Text = "Toplantı"; Bekle(0.1); typeof(Widget).GetField("secim", F).SetValue(w, "t2027-01-09"); C(w, "YeniGuncelle"); De("baska gun dugmede yazar", Dugme(p, "9 Oca Cmt") != null); Cek(p, "baska gun"); C(w, "Ekle"); De("o gune bir kez", son().tarih == "2027-01-09" && son().tekrar == "yok");
        yeni.Text = "Su iç"; Bekle(0.1); Bas(p, "Rutin"); De("yazdigi rutin kutusuna gecer", yeni.Text == "" && ry().Text == "Su iç"); Bas(p, "Vazgeç");
        Keyboard.ClearFocus(); Bekle(0.3); De("bosalinca kapanir, panel eski boyunda", Dugme(p, "Yarın") == null);
        for(int i = 0; i<14; i++) w.EkleGun("Deneme işi "+i, an.Date); yeni.Text = "uzun liste"; Bekle(0.3); De("uzun listede panel pencereden tasmaz", ((Grid)G(w, "panel")).ActualHeight+16 <= p.Height); Cek(p, "uzun liste"); yeni.Clear();
        foreach(var g in w.Gorevler.Where(x => x.metin.StartsWith("Deneme")).ToList()) w.Sil(g.id);
        w.Ayar.dil = "en"; w.Ayar.gorunum = "acik"; w.RenkleriKur(); w.DilDegisti(); yeni.Text = "call mom"; Bas(p, "+ Add a routine"); ry().Text = "Read a book"; Bas(p, "Every day"); Bas(p, "Every Monday"); De("Ingilizce", Dugme(p, "Later") != null && Dugme(p, "Tomorrow") != null && rk().Zaman == "h1"); Cek(p, "acik, Ingilizce");
        Sayfa("rutin.png", 5); De("resimler", true);
    }
}
