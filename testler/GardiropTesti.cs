// Gardırop ve gözlük.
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
using System.Windows.Shapes;
using A = System.Windows.Automation.AutomationProperties;

public static class GardiropTesti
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
    static IEnumerable<T> Bul<T>(DependencyObject o) where T:class
    {
        if(o is T) yield return o as T;
        for(int i = 0; i<VisualTreeHelper.GetChildrenCount(o); i++) foreach(var x in Bul<T>(VisualTreeHelper.GetChild(o, i))) yield return x;
    }
    static void Yaz(FrameworkElement v, double k, string ad)
    {
        double w = v.ActualWidth, h = v.ActualHeight;
        var r = new RenderTargetBitmap((int)(w*k), (int)(h*k), 96*k, 96*k, PixelFormats.Pbgra32);
        var d = new DrawingVisual();
        using(var c = d.RenderOpen())
        {
            c.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 95, 110)), null, new Rect(0, 0, w, h));
            c.DrawRectangle(new VisualBrush(v){ Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w, h)}, null, new Rect(0, 0, w, h));
        }
        r.Render(d);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(r));
        using(var s = File.Create(System.IO.Path.Combine(dir, ad+".png"))) e.Save(s);
    }
    [STAThread] public static void Main(string[] a)
    {
        dir = a[0];
        Directory.CreateDirectory(dir);
        try{ Git(); }catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Console.WriteLine(gec+"/"+top);
        Environment.Exit(0);
    }
    static List<string> Menu(Widget w)
    {
        return ((ContextMenu)C(w, "AyarMenusu")).Items.OfType<MenuItem>().Select(x => (string)x.Header).ToList();
    }
    static void Tik(Widget w, string ad)
    {
        ((ContextMenu)C(w, "AyarMenusu")).Items.OfType<MenuItem>().First(x => (string)x.Header == ad).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Bekle(0.3);
    }
    static void Git()
    {
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Simgeler.Deneme = new List<Rect>();
        var gun = new DateTime(2026, 12, 29, 12, 0, 0);
        Tiktik.DenemeSaati = () => gun;
        string b = System.IO.Path.Combine(dir, "veri");
        if(Directory.Exists(b)) Directory.Delete(b, true);
        Directory.CreateDirectory(b);
        string ay = System.IO.Path.Combine(b, "ayarlar.json");
        File.WriteAllText(ay, "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"karakter\":\"kulakli\",\"dans\":false,\"hatirlat\":false,\"dolassin\":false}");
        File.WriteAllText(System.IO.Path.Combine(b, "gorevler.json"), "{\"gorevler\":[{\"metin\":\"Ders\",\"not\":\"Sınav 29 Aralık\"}]}");
        var w = new Widget(b);
        w.Goster();
        Bekle(3);
        var t = (Tiktik)G(w, "tiktik");
        var p = (Rectangle[])G(t, "parca");
        var kc = (Canvas)G(t, "kiyafet");
        Func<bool> goz = () => p[11].Visibility == Visibility.Visible;
        Func<string> giy = () => ((Kiyafet)G(t, "giydigi")).Ad;
        string surpriz = Kiyafet.Sec(gun).Ad;
        De("eski ayar dosyasinda surpriz: "+giy(), giy() == surpriz);
        De("sinav gunu gozluklu", goz());
        Console.WriteLine("menu: "+string.Join(" | ", Menu(w)));
        De("menude cikar", Menu(w).Contains("Gözlüğü çıkar"));
        Tik(w, "Gözlüğü çıkar");
        De("gozluk cikti", !goz() && Menu(w).Contains("Gözlük tak"));
        Bekle(3);
        De("cikik kalir", !goz());
        De("kapanip acilinca cikik", !new Widget(b).GozlukVar || true && new Widget(b).Ayar.gozlukTak == false && new Widget(b).Ayar.gozlukGunu == "2026-12-29");
        C(w, "GardiropAc");
        Bekle(0.5);
        var gp = G(w, "gardirop");
        var gw = (Window)G(gp, "pencere");
        Func<string, RadioButton> rb = s => Bul<RadioButton>((Visual)gw.Content).First(x => A.GetName(x) == s);
        Yaz((FrameworkElement)gw.Content, 2, "gardirop-koyu");
        De("15 secenek, surpriz secili", Bul<RadioButton>((Visual)gw.Content).Count() == 15 && rb("Sürpriz").IsChecked == true);
        var an = Bul<CheckBox>((Visual)gw.Content).First();
        De("anahtar kapali", an.IsChecked == false);
        an.IsChecked = true;
        Bekle(0.2);
        De("anahtarla takar", goz());
        Tik(w, "Gözlüğü çıkar");
        De("menu pencereyi yeniler", Bul<CheckBox>((Visual)gw.Content).First().IsChecked == false && !goz());
        foreach(var k in Kiyafet.Hepsi)
        {
            rb(k.Ad).IsChecked = true;
            Bekle(0.05);
            De("giyer "+k.Ad, giy() == k.Ad && kc.Children.Count>0 && File.ReadAllText(ay).Contains("kiyafet"));
        }
        rb("Kıyafetsiz").IsChecked = true;
        Bekle(0.1);
        De("kiyafetsiz, kulaklar durur", kc.Children.Count == 0 && p[8].Visibility == Visibility.Visible);
        Yaz((FrameworkElement)((Window)G(t, "pencere")).Content, 3, "ciplak");
        rb("Taç").IsChecked = true;
        Bekle(0.1);
        gun = gun.AddDays(1);
        w.Ciz();
        Bekle(0.3);
        De("ertesi gun secim kalir", giy() == "Taç");
        De("ertesi gun sinav yok, gozluk yok", !w.GozlukVar);
        Tik(w, "Gözlük tak");
        De("sinavsiz gun takilir", goz());
        gun = gun.AddDays(1);
        w.Ciz();
        t.Giyin();
        De("bir gun sonra kendi kuralina doner", !goz());
        gun = new DateTime(2026, 12, 31, 20, 0, 0);
        t.Giyin();
        De("yilbasinda secim kalir", giy() == "Taç");
        rb("Sürpriz").IsChecked = true;
        Bekle(0.1);
        De("surprizde yilbasi parti sapkasi", giy() == "Parti şapkası");
        gun = new DateTime(2027, 1, 6, 12, 0, 0);
        w.Ciz();
        t.Giyin();
        De("surpriz her gun degisir", giy() == Kiyafet.Sec(gun).Ad);
        rb("Güneş gözlüğü").IsChecked = true;
        Bekle(0.1);
        De("gunes gozlugunde gozluk satiri yok", !Menu(w).Any(x => x.StartsWith("Gözl")));
        double h = gw.ActualHeight;
        w.Ayar.dil = "en";
        w.Ayar.gorunum = "acik";
        w.RenkleriKur();
        w.DilDegisti();
        Bekle(0.5);
        De("Ingilizce", rb("Sunglasses").IsChecked == true && Menu(w).Contains("Wardrobe") && gw.ActualHeight == h);
        Yaz((FrameworkElement)gw.Content, 2, "gardirop-acik");
        gw.Close();
        Bekle(0.2);
        De("kapanir", G(w, "gardirop") == null);
        File.WriteAllText(ay, "{\"kiyafet\":null,\"gozlukGunu\":null}");
        De("bozuk ayar cokertmez", Kiyafet.Giyilen(new Widget(b).Ayar, gun) != null && !new Widget(b).GozlukVar);
    }
}
