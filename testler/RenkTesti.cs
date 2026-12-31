// Renkler ve görünüş ayarı.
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

public static class RenkTesti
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
    static void Yaz(Visual v, double w, double h, double k, string ad, Color z)
    {
        var r = new RenderTargetBitmap((int)Math.Ceiling(w*k), (int)Math.Ceiling(h*k), 96*k, 96*k, PixelFormats.Pbgra32);
        var d = new DrawingVisual();
        using(var c = d.RenderOpen())
        {
            c.DrawRectangle(new SolidColorBrush(z), null, new Rect(0, 0, w, h));
            c.DrawRectangle(new VisualBrush(v){ Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w, h)}, null, new Rect(0, 0, w, h));
        }
        r.Render(d);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(r));
        using(var s = File.Create(System.IO.Path.Combine(dir, ad+".png"))) e.Save(s);
    }
    static void Cek(object p, string ad)
    {
        Bekle(0.35);
        var w = (Window)G(p, "pencere");
        Yaz((Visual)w.Content, w.ActualWidth, w.ActualHeight, 1.5, ad, Color.FromRgb(70, 95, 110));
    }
    static IEnumerable<T> Bul<T>(DependencyObject o) where T:class
    {
        if(o is T) yield return o as T;
        for(int i = 0; i<VisualTreeHelper.GetChildrenCount(o); i++) foreach(var x in Bul<T>(VisualTreeHelper.GetChild(o, i))) yield return x;
    }
    static void Kart(Ayar a, string ad, Color z)
    {
        var c = new Canvas{ Width = 5*170, Height = 3*170};
        RenderOptions.SetEdgeMode(c, EdgeMode.Aliased);
        int n = 0;
        foreach(var k in Kiyafet.Hepsi)
        {
            var t = Tiktik.Resim(a, k, "", 4, 4);
            t.RenderTransform = new ScaleTransform(6, 6);
            Canvas.SetLeft(t, n%5*170+37);
            Canvas.SetTop(t, n/5*170+70);
            c.Children.Add(t);
            var y = new TextBlock{ Text = k.Ad, FontSize = 13, Foreground = z.R>128?Brushes.Black:Brushes.White};
            Canvas.SetLeft(y, n%5*170+30);
            Canvas.SetTop(y, n/5*170+142);
            c.Children.Add(y);
            n++;
        }
        c.Measure(new Size(850, 510));
        c.Arrange(new Rect(0, 0, 850, 510));
        Yaz(c, 850, 510, 1.4, ad, z);
    }
    [STAThread] public static void Main(string[] a)
    {
        dir = a[0];
        Directory.CreateDirectory(dir);
        try{ Git(); }catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Console.WriteLine(gec+"/"+top);
        Environment.Exit(0);
    }
    static void Git()
    {
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Simgeler.Deneme = new List<Rect>();
        bool eskiVar = Karakter.EskiVar;
        Console.WriteLine("Eski.cs "+(eskiVar?"var":"yok"));
        var koyu = Color.FromRgb(38, 38, 36);
        Kart(new Ayar{ karakter = "kulakli"}, "kostum-lila", koyu);
        Kart(new Ayar{ karakter = "kulakli", tiktikRengi = "mavi"}, "kostum-mavi", Color.FromRgb(243, 241, 234));
        if(eskiVar) Kart(new Ayar{ karakter = "eski"}, "kostum-eski", koyu);
        string b = System.IO.Path.Combine(dir, "veri");
        if(Directory.Exists(b)) Directory.Delete(b, true);
        Directory.CreateDirectory(b);
        File.WriteAllText(System.IO.Path.Combine(b, "ayarlar.json"), "{\"gorunum\":\"koyu\",\"dil\":\"tr\"}");
        File.WriteAllText(System.IO.Path.Combine(b, "gorevler.json"), "{\"gorevler\":[{\"metin\":\"Bir\"}]}");
        var w = new Widget(b);
        w.Goster();
        Bekle(0.6);
        var t = (Tiktik)G(w, "tiktik");
        var p = (Rectangle[])G(t, "parca");
        Func<string> renk = () => ((SolidColorBrush)p[10].Fill).Color.ToString().Substring(3);
        De("eski ayar dosyasi: "+(eskiVar?"eski gorunus korunur ":"kulakli lila ")+renk(), eskiVar?renk() == "D97757" && p[8].Visibility == Visibility.Hidden:renk() == "A99BE0" && p[8].Visibility == Visibility.Visible);
        C(w, "AyarlarAc");
        Bekle(0.4);
        var ap = G(w, "ayarlar");
        var aw = (Window)G(ap, "pencere");
        Cek(ap, "ayar-1");
        Func<string, RadioButton> rb = s => Bul<RadioButton>((Visual)aw.Content).First(x => System.Windows.Automation.AutomationProperties.GetName(x).EndsWith(s));
        De("gorunus secimi "+(eskiVar?"var":"yok"), Bul<RadioButton>((Visual)aw.Content).Any(x => System.Windows.Automation.AutomationProperties.GetName(x) == "Görünüş: Kulaklı") == eskiVar);
        if(eskiVar)
        {
            De("eskide renkler gizli", !rb("Lila").IsVisible);
            rb("Kulaklı").IsChecked = true;
            Bekle(0.3);
        }
        De("kulakli lila: "+renk(), renk() == "A99BE0" && rb("Lila").IsVisible && rb("Lila").IsChecked == true && p.Where((x, i) => i != 4 && i != 5 && i<11).All(x => x.Fill == p[10].Fill || ((SolidColorBrush)x.Fill).Color == ((SolidColorBrush)p[10].Fill).Color));
        Cek(ap, "ayar-2");
        foreach(var r in Karakter.Renkler)
        {
            rb(": "+r[2]).IsChecked = true;
            Bekle(0.1);
            De("renk "+r[2], "#"+renk() == r[1] && (r[0] == "lila" || File.ReadAllText(System.IO.Path.Combine(b, "ayarlar.json")).Contains("\"tiktikRengi\":\""+r[0]+"\"")));
        }
        w.Ayar.gorunum = "acik";
        w.RenkleriKur();
        Cek(ap, "ayar-3");
        w.Ayar.gorunum = "koyu";
        w.RenkleriKur();
        rb(": Gök mavisi").IsChecked = true;
        w.Ayar.dil = "en";
        w.DilDegisti();
        Bekle(0.4);
        De("Ingilizcede secim durur", rb("Sky blue").IsChecked == true && renk() == "6FB3DD");
        Cek(ap, "ayar-en");
        w.Ayar.dil = "tr";
        w.DilDegisti();
        Bekle(0.3);
        var b2 = new Widget(b);
        De("yeniden acinca hatirlar", b2.Ayar.tiktikRengi == "mavi" && (!eskiVar || b2.Ayar.karakter == "kulakli"));
        if(eskiVar)
        {
            rb("Eski").IsChecked = true;
            Bekle(0.3);
            De("eskiye donus", renk() == "D97757" && p[8].Visibility == Visibility.Hidden && !rb("Lila").IsVisible);
            rb("Kulaklı").IsChecked = true;
            Bekle(0.2);
            De("renk unutulmaz", renk() == "6FB3DD" && rb(": Gök mavisi").IsChecked == true);
        }
        rb(": Lila").IsChecked = true;
        aw.Close();
        Bekle(0.3);
        w.TanitimAc();
        Bekle(0.4);
        var tn = G(w, "tanitim");
        var tw = (Window)G(tn, "pencere");
        double h1 = tw.ActualHeight;
        Cek(tn, "tanitim-1");
        var d = Bul<RadioButton>((Visual)tw.Content).First(x => System.Windows.Automation.AutomationProperties.GetName(x).EndsWith("Şeker pembe"));
        d.IsChecked = true;
        Bekle(0.3);
        Cek(tn, "tanitim-pembe");
        De("tanitimda renk aninda degisir", renk() == "F29CB7" && d.IsLoaded && tw.ActualHeight == h1);
        w.Ayar.dil = "en";
        w.DilDegisti();
        Bekle(0.3);
        Cek(tn, "tanitim-en");
        De("tanitim boyu ayni", tw.ActualHeight == h1);
        tw.Close();
        // haller
        w.Ayar.tiktikRengi = "lila";
        w.TiktikGorunusu();
        var hs = (Hal[])Enum.GetValues(typeof(Hal));
        Console.WriteLine("haller "+hs.Length);
    }
}
