// Sulama: bitki büyüyünce Tiktik masaüstünde sular; diğer tiklerde yalnız sevinir.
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

public static class SulamaTesti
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
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"kiyafet\":\"Noel şapkası\",\"tiktikRengi\":\"lila\",\"karakter\":\"kulakli\"}");
        File.WriteAllText(Path.Combine(veri, "gorevler.json"), "{\"gorevler\":[" + string.Join(",", Enumerable.Range(1, 6).Select(i => "{\"metin\":\"is" + i + "\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"}")) + "]}");
        var w = new Widget(veri);
        w.Goster();
        t = (Tiktik)WG(w, "tiktik");
        var ay = w.Ayar;
        try{ Calis(w, ay, d => an = an.AddSeconds(d)); }
        catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static Widget wd;
    static CheckBox Kutu(int i)
    {
        var l = new List<CheckBox>(); Topla((DependencyObject)WG(wd, "liste"), l);
        return l.First(k => AutomationProperties.GetName(k).Contains("is"+i) || Metin(k).Contains("is"+i));
    }
    static void Topla(DependencyObject o, List<CheckBox> l)
    {
        if(o is CheckBox) l.Add((CheckBox)o);
        foreach(var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) Topla(c, l);
    }
    static string Metin(DependencyObject o)
    {
        for(var p = LogicalTreeHelper.GetParent(o); p != null && p != WG(wd, "liste"); p = LogicalTreeHelper.GetParent(p)) { string s = Yazilar(p); if(s.Length>0) return s; }
        return "";
    }
    static string Yazilar(DependencyObject o){ return (o is TextBlock ? new System.Windows.Documents.TextRange(((TextBlock)o).ContentStart, ((TextBlock)o).ContentEnd).Text : "") + string.Concat(LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>().Select(c => Yazilar(c))); }
    static void Tikla(int i){ var k = Kutu(i); k.IsChecked = !(k.IsChecked == true); k.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); }
    static bool Bitki{ get{ return ((UIElement)G("toprak")).Visibility == Visibility.Visible; } }
    static int Asama{ get{ return (int)G("bitkiAsama"); } }
    static void Yere(double x){ S("sulanacak", false); S("hal", Hal.Dur); S("alan", G("alan")); var al = (Rect)G("alan"); S("x", x); S("y", al.Bottom); C("Oturt", C("YerBul")); C("Basla", Hal.Dur, 30.0); }

    static void Calis(Widget w, Ayar ay, Action<double> gec)
    {
        wd = w; ay.dolassin = true;
        var b = (Bahce)WG(w, "bahce"); DateTime gun = Widget.Bugun();
        Yere(600);
        Tikla(1);
        De("ilk is: once sevinir", H == Hal.Kutla && !Bitki && (bool)G("sulanacak"));
        De("sonra sular", Olana(() => H == Hal.Sula, 2.5));
        Bekle(0.8); De("toprak cikar, bitki henuz yok", Bitki && ((Image)G("bitki")).Source == null && ((string)G("esyaAdi")).StartsWith("sula"));
        De("filiz buyur", Olana(() => Asama == 1, 2) && b.Al(gun).Asama == 1 && !(bool)G("sulanacak"));
        De("bitince toprak kalkar", Olana(() => H != Hal.Sula, 3) && !Bitki);

        Tikla(2); De("ikinci is bitkiyi buyutmez, yalniz sevinir", H == Hal.Kutla && !(bool)G("sulanacak")); Bekle(1.7); De("sulamaz", H != Hal.Sula && !Bitki);

        // Yarısı: elde tutulurken büyür, bırakınca sular
        Yere(600); C("Tut"); Tikla(3); De("eldeyken bekler", H == Hal.Tutulu && (bool)G("sulanacak") && !Bitki);
        S("basili", false); C("Firlat"); De("inince sular", Olana(() => H == Hal.Sula, 8)); Bekle(0.8);
        De("eski bitkiyi gosterir", Asama == 1);
        C("Tut"); De("sularken tutunca bitki kaybolur", !Bitki && (bool)G("sulanacak"));
        S("basili", false); C("Firlat"); De("yeniden sular, cicek acar", Olana(() => H == Hal.Sula && Asama == 2 && !(bool)G("sulanacak"), 10));
        Olana(() => H != Hal.Sula, 3);

        // Tiki geri alıp yeniden atmak
        Yere(600); Tikla(3); Tikla(3); De("ayni tik ikinci kez sulamaz", b.Al(gun).Asama == 2 && H == Hal.Kutla && !(bool)G("sulanacak"));

        // Sularken yeni tik: bölünmez
        Yere(600); t.Kutla(false, gun, 0, 1); Olana(() => H == Hal.Sula, 3); Bekle(0.3);
        Tikla(4); De("sularken buyutmeyen tik bolmez", H == Hal.Sula && Bitki);
        t.Kutla(false, gun, 1, 2); De("buyuten tik eklenir", H == Hal.Sula && (int)G("sulamaSonra") == 2 && (int)G("sulamaOnce") == 0);
        Olana(() => !(bool)G("sulanacak"), 3); t.Kutla(false, gun, 2, 3); De("buyudukten sonra yeniden sular", H == Hal.Sula && (bool)G("sulanacak") && D("gecen")<1);
        De("agac olur", Olana(() => Asama == 3 && !(bool)G("sulanacak"), 3)); Olana(() => H != Hal.Sula, 3);

        // Yer: kenarda öbür yana döner, simgeden iner
        var al = (Rect)G("alan");
        Yere(al.Left+30); S("yon", -1); t.Kutla(false, gun, 0, 1); De("sol kenarda saga doner", Olana(() => H == Hal.Sula, 3) && (int)G("yon") == 1);
        var sag = (double)G("ustunde").GetType().GetField("X2").GetValue(G("ustunde"));
        Yere(sag); S("yon", 1); t.Kutla(false, gun, 0, 1); De("sag kenarda sola doner", Olana(() => H == Hal.Sula, 3) && (int)G("yon") == -1);
        S("sulanacak", false); S("x", 424.0); S("y", 290.0); C("Dus"); Olana(() => (bool)G("yerde"), 4); C("Basla", Hal.Dur, 30.0);
        De("klasorun ustunde", (int)G("ustunde").GetType().GetField("Tur").GetValue(G("ustunde")) == 2);
        t.Kutla(false, gun, 1, 2); De("yere inip sular", Olana(() => H == Hal.Sula, 14) && (int)G("ustunde").GetType().GetField("Tur").GetValue(G("ustunde")) == 0);

        // Vazgeçme ve odak
        Yere(600); t.Kutla(false, gun, 1, 2); S("sulamaAn", D("sulamaAn")-61); Bekle(1.8); De("bir dakika gecince vazgecer", H != Hal.Sula && !(bool)G("sulanacak"));
        Yere(600); t.OdakBaslat(); t.Kutla(false, gun, 1, 2); De("odakta sulamaz", !(bool)G("sulanacak")); De("masasina doner", Olana(() => H == Hal.Odak, 3)); t.OdakBirak();

        // Hepsi bitti: panelin üstündeyken panel kapanır, iner ve sular
        var p = w.PanelYeri;
        if(p.IsEmpty){ typeof(Widget).GetMethod("AcKapa", F).Invoke(w, new object[]{ true, false }); Bekle(0.5); p = w.PanelYeri; }
        S("x", p.Left+p.Width/2); S("y", p.Top); C("Oturt", C("YerBul")); C("Basla", Hal.Dur, 30.0);
        De("panelin ustunde", (int)G("ustunde").GetType().GetField("Tur").GetValue(G("ustunde")) == 1);
        Tikla(5); Tikla(6); De("hepsi bitince agac", b.Al(gun).Asama == 3 && (bool)G("sulanacak"));
        De("panel kapanir, yerde sular", Olana(() => w.PanelYeri.IsEmpty && H == Hal.Sula && (int)G("ustunde").GetType().GetField("Tur").GetValue(G("ustunde")) == 0, 10));
        De("agac cikar", Olana(() => Asama == 3, 4));

        // Görüntüler: konfeti bitince
        De("konfeti kaybolur", Olana(() => H != Hal.Sula && ((Canvas)G("isik")).Children.Count == 0, 5));
        C("Hizlan", 100000);
        S("yon", -1); ((Border)G("balonYazi")).Visibility = Visibility.Collapsed;
        foreach(var m in new[]{ new DateTime(2027, 1, 5), new DateTime(2027, 4, 9), new DateTime(2027, 7, 3), new DateTime(2027, 10, 6) })
            foreach(var z in new[]{ new[]{ 0, 1 }, new[]{ 1, 2 }, new[]{ 2, 3 } })
            {
                S("sulamaGunu", m); S("sulamaOnce", z[0]); S("sulamaSonra", z[1]);
                S("yon", z[0] == 1 ? 1 : -1);
                Poz2(z[0] == 0 ? 1.0 : 1.2, m.Month+". ay "+z[0]+" sular"); Poz2(2.6, m.Month+". ay "+z[1]+" buyudu");
            }
        Poz2(0.2, "cikiyor"); Poz2(3.4, "cekiliyor");
        Sayfa("sulama.png", 6);
    }
    static void Poz2(double g, string ad){ S("hal", Hal.Sula); S("kare", 0); S("gecen", g); C("Poz"); Cek(ad); }
}
