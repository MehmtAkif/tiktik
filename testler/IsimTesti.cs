// İçinde olunan haftanın kartı (Haftam) ve karaktere ad verme.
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

public static class IsimTesti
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

    static Widget w; static Tiktik t;
    static string Ipucu{ get{ return (string)((FrameworkElement)((Grid)((Window)G(t, "pencere")).Content).Children[0]).ToolTip; } }
    static object Kart{ get{ return G(w, "haftaKarti"); } }
    static string KartYazi{ get{ var c = (Canvas)G(Kart, "kart"); return string.Join("|", c.Children.OfType<TextBlock>().Select(x => x.Text).Concat(c.Children.OfType<Viewbox>().Select(x => ((TextBlock)x.Child).Text))); } }
    static string Menu{ get{ return string.Join("|", ((ContextMenu)C(w, "AyarMenusu")).Items.OfType<MenuItem>().Select(m => (string)m.Header)); } }
    static Button HaftamD{ get{ return (Button)((Window)G(w, "pencere")).FindName("Haftam"); } }
    static void Tikla(Button b){ b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Bekle(0.2); }
    static void Git(DateTime d){ an = d; C(w, "DakikaBak"); }
    static void Kapat(object p){ ((Window)G(p, "pencere")).Close(); Bekle(0.1); }
    static TextBox Kutu(object p){ return Bul<TextBox>((Visual)((Window)G(p, "pencere")).Content).First(); }
    static string Basligi(object p){ return ((TextBlock)G(p, "ad")).Text; }
    static string Hepsi(object p){ return string.Join("|", Bul<TextBlock>((Visual)((Window)G(p, "pencere")).Content).Select(x => x.Text)); }

    static void Calis()
    {
        string b = Path.Combine(dir, "veri"); Directory.CreateDirectory(b);
        string ayarYolu = Path.Combine(b, "ayarlar.json");
        File.WriteAllText(ayarYolu, "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"yok\",\"kostumBitki\":99,\"sonKart\":\"2026-12-28\"}");
        File.WriteAllText(Path.Combine(b, "gorevler.json"), "{\"gorevler\":[{\"metin\":\"Bir\",\"tekrar\":\"hergun\"},{\"metin\":\"İki\",\"tekrar\":\"hergun\"}]}");
        File.WriteAllText(Path.Combine(b, "bahce.json"), "{\"2026-12-30\":[4,5,2]}");
        an = new DateTime(2027, 1, 4, 9, 0, 0);
        w = new Widget(b); w.Goster(); Bekle(0.5); t = (Tiktik)G(w, "tiktik");

        // ---- Haftam ----
        De("listede dugme ve adi", HaftamD.IsVisible && (string)HaftamD.ToolTip == "Haftam" && System.Windows.Automation.AutomationProperties.GetName(HaftamD) == "Haftam");
        De("menude sirasi", Menu.Contains("Haftalık takvim|Haftam|Geçen haftam|Bahçe"));
        Tikla(HaftamD); De("pazartesi sabahi bos hafta: "+KartYazi, KartYazi.Contains("Bu hafta|Henüz biten iş yok.|Bir iş bitince ilk filiz çıkar.") && KartYazi.Contains("Pzt|0/2|Sal|Çar") && KartYazi.Contains("4|OCAK"));
        Cek(Kart, "bos hafta"); De("gecen haftanin zarfina dokunmaz", w.Ayar.sonKart == "2026-12-28");
        w.Degistir(w.Gorevler[0].id, q => q.bitenler.Add("2027-01-04")); C(w, "Say", false); Bekle(0.2); De("acikken is bitince guncellenir: "+KartYazi, KartYazi.Contains("1 iş bitirdin!"));
        C(w, "KartAc"); De("acik kart gecen haftaya doner", KartYazi.Contains("Geçen hafta|4 iş")); Tikla(HaftamD); De("geri bu haftaya", KartYazi.Contains("Bu hafta|1 iş"));
        Kapat(Kart); De("kapanir", Kart == null);
        var gunler = (SortedDictionary<string, Bahce.Gun>)G(w.Bahcesi, "gunler");
        Action<string, int, int> ekle = (g, x, y) => gunler[g] = new Bahce.Gun{ Biten = x, Toplam = y, Asama = Bahce.Asama(x, y) };
        ekle("2027-01-04", 1, 6); ekle("2027-01-05", 1, 6); Git(new DateTime(2027, 1, 6, 12, 0, 0)); Tikla(HaftamD); De("yalniz filiz", KartYazi.Contains("2 filiz büyüdü.|Hafta daha bitmedi.")); Kapat(Kart);
        ekle("2027-01-04", 5, 7); ekle("2027-01-05", 6, 6); ekle("2027-01-06", 3, 8); Git(new DateTime(2027, 1, 7, 15, 0, 0)); w.OdakKaydi.Ekle(an, 6, 150);
        Tikla(HaftamD); De("hafta ortasi: "+KartYazi, KartYazi.Contains("14 iş bitirdin!|Şimdilik en iyi günün salı.|1 ağaç, 1 çiçek, 1 filiz.|2 saat 30 dakika odaklandın.") && KartYazi.Contains("7|OCAK") && KartYazi.EndsWith("TİKTİK"));
        Cek(Kart, "hafta ortasi"); Kapat(Kart);

        // Pazar: 20:00'den önce sürüyor, sonra zarfla aynı kart
        ay_ = w.Ayar; Git(new DateTime(2027, 1, 10, 19, 0, 0)); Tikla(HaftamD); De("pazar 19:00 hala suruyor", KartYazi.Contains("Şimdilik") && ay_.sonKart == "2026-12-28"); Kapat(Kart);
        Git(new DateTime(2027, 1, 10, 20, 0, 0)); De("zarf yine gelir", t.ZarfVar); Tikla(HaftamD);
        De("zarf varken Haftam ayni karti acar, zarf kalkar", KartYazi.Contains("En iyi günün salıydı.") && !t.ZarfVar && ay_.sonKart == "2027-01-04"); Kapat(Kart);

        // ---- Ad ----
        Git(new DateTime(2027, 1, 12, 10, 0, 0));
        De("ad verilmemisse Tiktik", w.Adi == "Tiktik" && Ipucu.StartsWith("Tiktik: "));
        w.TanitimAc(); Bekle(0.4); var tn = G(w, "tanitim"); var tw = (Window)G(tn, "pencere"); double boy = tw.ActualHeight;
        De("tanitim sorar", Basligi(tn) == "Merhaba, ben Tiktik" && Hepsi(tn).Contains("Adım ne olsun?") && Kutu(tn).Text == "Tiktik" && Hepsi(tn).Contains("Rengim"));
        Cek(tn, "tanitim"); Kutu(tn).Text = "Pamuk"; Bekle(0.2); Cek(tn, "Pamuk yazinca");
        De("yazdikca baslik, ipucu ve dosya degisir", Basligi(tn) == "Merhaba, ben Pamuk" && Ipucu.StartsWith("Pamuk: ") && File.ReadAllText(ayarYolu).Contains("\"ad\":\"Pamuk\"") && tw.ActualHeight == boy);
        w.Ayar.dil = "en"; w.DilDegisti(); Bekle(0.3); De("Ingilizcede ad durur", Basligi(tn) == "Hi, I'm Pamuk" && Kutu(tn).Text == "Pamuk" && Hepsi(tn).Contains("What should my name be?") && tw.ActualHeight == boy); Cek(tn, "en");
        typeof(Tanitim).GetMethod("Git", F).Invoke(tn, new object[]{ 3 }); Bekle(0.2); De("son sayfa", Hepsi(tn).Contains("Let me wander") && tw.ActualHeight == boy);
        w.Ayar.dil = "tr"; w.DilDegisti(); Bekle(0.3); De("son sayfa Turkce", Hepsi(tn).Contains("Masaüstünde gezeyim") && Hepsi(tn).Contains("Müzikte dans edeyim")); Kapat(tn);

        C(w, "AyarlarAc"); Bekle(0.4); var ap = G(w, "ayarlar");
        De("ayarlarda ad kutusu", Kutu(ap).Text == "Pamuk" && Hepsi(ap).Contains("|Pamuk|") && Hepsi(ap).Contains("|Adı|") && Hepsi(ap).Contains("|Rengi|") && Hepsi(ap).Contains("|Gezsin|"));
        Kutu(ap).Text = "Boncuk"; Bekle(0.2); De("ayarlardan degisir", w.Adi == "Boncuk" && Hepsi(ap).Contains("|Boncuk|") && Ipucu.StartsWith("Boncuk: ")); Cek(ap, "ayarlar");
        Tikla(HaftamD); De("pulda ad", KartYazi.EndsWith("BONCUK"));
        Kutu(ap).Text = "  İnci  "; De("bosluk atilir, pul hemen degisir, Turkce buyuk harf", w.Adi == "İnci" && KartYazi.EndsWith("İNCİ"));
        Kutu(ap).Text = "WWWWWWWWWWWW"; Bekle(0.1); var v = ((Canvas)G(Kart, "kart")).Children.OfType<Viewbox>().First(); De("en genis ad pula sigar: "+v.DesiredSize.Width, v.DesiredSize.Width <= 68); 
        Kutu(ap).Text = "Karabiberli"; Cek(Kart, "uzun ad"); Kapat(Kart);
        Kutu(ap).Text = ""; De("bos birakilirsa Tiktik", w.Adi == "Tiktik" && w.Ayar.ad == ""); De("kutu siniri", Kutu(ap).MaxLength == 12);
        w.AdVer("Çok uzun bir isim yazdım"); De("dosyadan uzun gelirse kisalir: "+w.Adi, w.Adi.Length <= 12); w.AdVer("Pamuk");
        ((Window)G(ap, "pencere")).MaxHeight = 400; Bekle(0.3); var sv = Bul<ScrollViewer>((Visual)((Window)G(ap, "pencere")).Content).First(x => x.Content is StackPanel);
        De("kucuk ekranda ayarlar kayar", ((Window)G(ap, "pencere")).ActualHeight <= 400 && sv.ScrollableHeight > 100); Kapat(ap);
        De("yeniden acinca hatirlar", new Widget(b).Adi == "Pamuk");
        File.WriteAllText(ayarYolu, "{\"dil\":\"tr\",\"ad\":null}"); De("bos deger sorun cikarmaz", new Widget(b).Adi == "Tiktik");

        // Başlangıç kısayolu (gerçek klasöre dokunmaz)
        string lnk = Path.Combine(dir, "deneme.lnk"), exe1 = Path.Combine(dir, "bir", "Tiktik.exe"), exe2 = Path.Combine(dir, "iki ğ", "Tiktik.exe"); foreach(var x in new[]{ exe1, exe2 }){ Directory.CreateDirectory(Path.GetDirectoryName(x)); File.WriteAllText(x, ""); }
        Func<string> hedef = () => { dynamic kb = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); return (string)kb.CreateShortcut(lnk).TargetPath; };
        Widget.AcilisOnar(lnk, exe1); De("ayar kapaliyken kisayol olusturmaz", !File.Exists(lnk));
        typeof(Widget).GetMethod("KisayolYaz", F).Invoke(null, new object[]{ lnk, exe1 }); Widget.AcilisOnar(lnk, exe2); De("gosterdigi dosya duruyorsa dokunmaz", hedef() == exe1);
        File.Delete(exe1); Widget.AcilisOnar(lnk, exe2); De("program tasinmissa yeni yerini gosterir", hedef() == exe2);

        // Liste görüntüsü
        var pw = (Window)G(w, "pencere"); C(w, "AcKapa", true, false); Bekle(0.3); Cek(pw, "liste");
        Sayfa("isim.png", 4);
    }
    static Ayar ay_;
    static void Cek(object p, string ad){ Cek((Window)G(p, "pencere"), ad); }
}
