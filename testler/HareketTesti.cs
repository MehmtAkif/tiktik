// Tiktik'in hareketleri: fırlatma, balon, tıklama, dans, yılbaşı, altından klasör çekilmesi.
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

public static class HareketTesti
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
    static void Poz(Hal h, double g, string ad)
    {
        S("gecen", 0.0);
        S("aci", 0.0);
        S("hal", h);
        S("gecen", g);
        C("Poz");
        Cek(ad ?? (h+" "+g));
    }
    [STAThread] public static void Main(string[] a)
    {
        dir = a[0];
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Tiktik.DenemeSaati = () => new DateTime(2026, 12, 30, 14, 0, 0); // yılbaşı gecesi çalıştırılırsa gerçek havai fişek karışmasın
        Simgeler.Deneme = new List<Rect>{ new Rect(13, 2, 48, 48), new Rect(13, 100, 48, 48), new Rect(88, 2, 48, 48), new Rect(1138, 590, 48, 48), new Rect(1213, 590, 48, 48), new Rect(1288, 590, 48, 48), new Rect(1363, 590, 48, 48), new Rect(1438, 590, 48, 48)};
        string veri = Path.Combine(dir, "veri");
        Directory.CreateDirectory(veri);
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\"}");
        var w = new Widget(veri);
        w.Goster();
        t = (Tiktik)typeof(Widget).GetField("tiktik", F).GetValue(w);
        try
        {
            switch(a[1])
            {
                case "sevme": SevDans(w);
                break;
                case "yilbasi": Yilbasi(w);
                break;
                case "cekme": Cekme(w);
                break;
                case "secim": Secim(w);
                break;
                default: Calis(w);
                break;
            }
        }
        catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }
    static void Calis(Widget w)
    {
        var alan = (Rect)G("alan");
        var ol = D("olcek");
        Console.WriteLine("alan "+alan+" olcek "+ol+" panel "+w.PanelYeri+" x,y "+D("x")+","+D("y"));
        Tiktik.DenemeFaresi = new Point(500, 500);
        S("yon", 1);
        Poz(Hal.Dur, 1, null);
        Poz(Hal.Yuru, 0.05, null);
        Poz(Hal.Yuru, 0.2, null);
        Poz(Hal.Kurcala, 0.05, null);
        Poz(Hal.Kurcala, 0.3, null);
        Poz(Hal.Kartopu, 0.2, null);
        Poz(Hal.Kartopu, 0.7, null);
        Poz(Hal.Otur, 1, "Otur yer");
        var u = G("ustunde");
        object k = u;
        u.GetType().GetField("Tur").SetValue(k, 2);
        S("ustunde", k);
        Poz(Hal.Otur, 1, "Otur simge");
        u.GetType().GetField("Tur").SetValue(k, 0);
        S("ustunde", k);
        Poz(Hal.Su, 0.3, null);
        Poz(Hal.Su, 1.8, null);
        Poz(Hal.Kitap, 1, null);
        Poz(Hal.Esne, 1.5, null);
        Poz(Hal.Uyu, 0.5, null);
        Poz(Hal.Uyu, 1.0, null);
        Poz(Hal.Uyan, 0.1, null);
        Poz(Hal.ElSalla, 0.1, null);
        S("kare", 5);
        Poz(Hal.Kutla, 0.2, null);
        Poz(Hal.Balon, 0.4, null);
        Poz(Hal.Havada, 0.1, null);
        Poz(Hal.Tutulu, 0.1, null);
        Poz(Hal.Sersem, 0.3, null);
        C("Soyle", "Su içtin mi?", 4.0);
        Poz(Hal.Su, 0.3, "balon yazi");
        ((UIElement)G("balonYazi")).Visibility = Visibility.Collapsed;
        typeof(Widget).GetField("sinavGunu", F).SetValue(w, true);
        S("esyaAdi", "?");
        Poz(Hal.Dur, 1, "sinav Dur");
        Poz(Hal.Kitap, 1, "sinav Kitap");
        typeof(Widget).GetField("sinavGunu", F).SetValue(w, false);
        S("yon", -1);
        Poz(Hal.Kurcala, 0.3, "sola Kurcala");
        S("yon", 1);
        Sayfa("pozlar.png", 7);
        // sarkaç: 0,5 sn dur, sola 900 px/sn 0,6 sn, sonra dur
        double fx = 1500, fy = 700, z = 0;
        Tiktik.DenemeFaresi = new Point(fx, fy);
        C("Tut");
        double mn = 0, mx = 0, durulma = 0;
        var sb = "";
        for(int i = 0; i<62*6; i++)
        {
            z = i/62.0;
            if(z >= 0.5 && z<1.1) fx -= 900/62.0;
            Tiktik.DenemeFaresi = new Point(Math.Round(fx), fy);
            C("Sallan", 1/62.0);
            double ac = D("aci");
            mn = Math.Min(mn, ac);
            mx = Math.Max(mx, ac);
            if(Math.Abs(ac)>4) durulma = z;
            if(i%6 == 0) sb += ac.ToString("0")+" ";
            if(i%8 == 0 && z >= 0.5 && z<2.6) Cek("t="+z.ToString("0.00")+" aci "+ac.ToString("0"));
        }
        Console.WriteLine("SOLA cekis: aci "+sb+"\n en sag (eksi=govde sagda) "+mn.ToString("0")+" en sol "+mx.ToString("0")+" durulma "+(durulma-1.1).ToString("0.0")+" sn");
        Sayfa("sarkac.png", 6);
        C("Firlat");
        Console.WriteLine("birakinca hal="+G("hal")+" x,y="+D("x")+","+D("y"));
        // 400 rastgele fırlatma
        var rz = new Random(4);
        int disari = 0, takildi = 0, sersem = 0;
        var son = new Dictionary<string, int>();
        double enUzun = 0;
        for(int n = 0; n<400; n++)
        {
            S("x", alan.Left+30+rz.NextDouble()*(alan.Width-60));
            S("y", alan.Top+40+rz.NextDouble()*(alan.Height-60));
            C("Dus");
            S("vx", (rz.NextDouble()-0.5)*6400);
            S("vy", (rz.NextDouble()-0.5)*5200);
            S("acisal", 500.0);
            int ad = 0;
            while((Hal)G("hal") == Hal.Havada && ad<3000)
            {
                C("Uc", 1/60.0);
                ad++;
                double X = D("x"), Y = D("y");
                if(X<alan.Left || X>alan.Right || Y>alan.Bottom+0.5 || Y<alan.Top) disari++;
            }
            if(ad >= 3000) takildi++;
            if((Hal)G("hal") == Hal.Sersem) sersem++;
            enUzun = Math.Max(enUzun, ad/60.0);
            object o = G("ustunde");
            string y = "tur"+o.GetType().GetField("Tur").GetValue(o);
            son[y] = (son.ContainsKey(y)?son[y]:0)+1;
            if(Math.Abs(D("y")-(double)o.GetType().GetField("Y").GetValue(o))>0.6) Console.WriteLine("havada kaldi");
        }
        Console.WriteLine("firlatma 400: disari "+disari+" takilan "+takildi+" sersem "+sersem+" en uzun "+enUzun.ToString("0.0")+" sn; indigi yer "+string.Join(" ", son.Select(p => p.Key+"="+p.Value)));
        De("400 firlatmada ekrandan cikmaz, takilmaz", disari == 0 && takildi == 0);
        // simge turu
        var sim = (System.Collections.IList)C("SimgeleriAl");
        Console.WriteLine("simge "+sim.Count);
        int ok = 0;
        foreach(Rect r in sim)
        {
            S("x", r.Left+24);
            S("y", alan.Bottom);
            object yer = C("Zemin");
            C("Oturt", yer);
            S("balonHedefY", r.Top+3);
            S("balonX", r.Left+24);
            C("BalonaBin");
            int ad = 0;
            while((Hal)G("hal") == Hal.Balon && ad++<4000) C("BalonlaCik", 1/30.0);
            ad = 0;
            while((Hal)G("hal") == Hal.Havada && ad++<3000) C("Uc", 1/60.0);
            object o = G("ustunde");
            bool iyi = (int)o.GetType().GetField("Tur").GetValue(o) == 2 && Math.Abs(D("y")-r.Top-3)<1;
            if(iyi) ok++;
            else Console.WriteLine("  olmadi "+r+" -> "+D("x")+","+D("y"));
        }
        Console.WriteLine("balonla simgeye inen "+ok+"/"+sim.Count);
        De("balonla butun simgelere iner", ok == sim.Count && ok>0);
        int zip = 0, den = 0;
        for(int n = 0; n<60; n++)
        {
            if(!(bool)C("KomsuyaZipla")) break;
            den++;
            int ad = 0;
            while((Hal)G("hal") == Hal.Havada && ad++<3000) C("Uc", 1/60.0);
            object o = G("ustunde");
            if((int)o.GetType().GetField("Tur").GetValue(o) == 2) zip++;
        }
        Console.WriteLine("simgeden simgeye ziplama "+zip+"/"+den);
        De("simgeden simgeye ziplar", zip == den && den>0);
        Console.WriteLine(gec+"/"+top_);
    }

    static void Bekle(double sn)
    {
        var f = new System.Windows.Threading.DispatcherFrame();
        var z = new System.Windows.Threading.DispatcherTimer{ Interval = TimeSpan.FromSeconds(sn)};
        z.Tick += delegate
        {
            z.Stop();
            f.Continue = false;
        };
        z.Start();
        System.Windows.Threading.Dispatcher.PushFrame(f);
    }

    static void Secim(Widget w)
    {
        var say = new SortedDictionary<string, int>();
        Tiktik.DenemeFaresi = new Point(500, 500);
        int hata = 0;
        foreach(int tur in new[]{ 0, 2})
        {
            say.Clear();
            for(int i = 0; i<1500; i++)
            {
                if(tur == 0)
                {
                    S("x", 900.0);
                    C("Oturt", C("Zemin"));
                }
                else
                {
                    var sim = (System.Collections.IList)C("SimgeleriAl");
                    C("Oturt", T.GetMethod("SimgeYeri", F).Invoke(null, new object[]{ sim[i%sim.Count]}));
                    var o = G("ustunde");
                    S("x", (double)o.GetType().GetField("X1").GetValue(o)+20);
                    S("y", (double)o.GetType().GetField("Y").GetValue(o));
                }
                S("sonrakiVar", false);
                S("balonVar", false);
                S("kenardanIn", false);
                S("hal", Hal.Dur);
                try{ C("Sec"); }catch(Exception e)
                {
                    hata++;
                    if(hata<3) Console.WriteLine(e.InnerException);
                }
                string h = G("hal").ToString();
                say[h] = (say.ContainsKey(h)?say[h]:0)+1;
            }
            Console.WriteLine("tur"+tur+": "+string.Join(" ", say.Select(p => p.Key+"="+p.Value)));
        }
        De("3000 secimde hata yok", hata == 0);
        Console.WriteLine(gec+"/"+top_);
    }

    static int Tur()
    {
        var o = G("ustunde");
        return (int)o.GetType().GetField("Tur").GetValue(o);
    }
    static void Kondur(Rect r)
    {
        S("cekilen", Rect.Empty);
        var y = T.GetMethod("SimgeYeri", F).Invoke(null, new object[]{ r});
        S("x", r.Left+24);
        C("Oturt", y);
        C("Basla", Hal.Otur, 60.0);
    }
    static void Cekme(Widget w)
    {
        Tiktik.DenemeTusu = false;
        Tiktik.DenemeFaresi = new Point(300, 300);
        Bekle(1);
        var l = ((System.Collections.IList)C("SimgeleriAl")).Cast<Rect>().ToList();
        int gecti = 0, toplam = 0;
        Action<string, bool> de = (ad, ok) =>
        {
            toplam++;
            if(ok) gecti++;
            Console.WriteLine((ok?"gecti  ":"KALDI  ")+ad+"  hal="+G("hal")+" y="+D("y").ToString("0")+" tur="+Tur());
        };
        Rect r = l[1], k = l[3];
        Kondur(r);
        Bekle(0.3);
        de("simgede oturuyor", Tur() == 2 && (Hal)G("hal") == Hal.Otur);
        Tiktik.DenemeFaresi = new Point(r.Left+20, r.Top+30);
        Tiktik.DenemeTusu = true;
        Bekle(0.3);
        de("yalniz tiklama: dusmez", Tur() == 2 && (Hal)G("hal") == Hal.Otur);
        Tiktik.DenemeFaresi = new Point(r.Left+45, r.Top+60);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while((Hal)G("hal") != Hal.Havada && sw.ElapsedMilliseconds<3000) Bekle(0.005);
        de("cekince duser ("+sw.ElapsedMilliseconds+" ms)", (Hal)G("hal") == Hal.Havada);
        Bekle(2.5);
        de("yere indi", Tur() == 0 && Math.Abs(D("y")-((Rect)G("alan")).Bottom)<1);
        Tiktik.DenemeTusu = false;
        Bekle(0.6);
        de("birakinca izleme durur", !((System.Windows.Threading.DispatcherTimer)G("cekmeBak")).IsEnabled && ((Rect)G("cekilen")).IsEmpty);
        Kondur(r);
        Bekle(0.2);
        Tiktik.DenemeFaresi = new Point(k.Left+20, k.Top+20);
        Tiktik.DenemeTusu = true;
        Bekle(0.1);
        Tiktik.DenemeFaresi = new Point(k.Left+20, k.Top+120);
        Bekle(0.4);
        de("baska klasor cekilince dusmez", Tur() == 2 && (Hal)G("hal") != Hal.Havada);
        Tiktik.DenemeTusu = false;
        Bekle(0.6);
        Kondur(r);
        Bekle(0.2);
        Tiktik.DenemeFaresi = new Point(r.Left+20, r.Bottom+20);
        Tiktik.DenemeTusu = true;
        Bekle(0.06);
        Tiktik.DenemeFaresi = new Point(r.Left+400, r.Top+200);
        Bekle(0.1);
        de("adindan hizli cekince duser", (Hal)G("hal") == Hal.Havada || Tur() == 0);
        Tiktik.DenemeTusu = false;
        Bekle(2.5);
        Kondur(r);
        Bekle(0.2);
        Tiktik.DenemeFaresi = new Point(r.Left-200, r.Top+200);
        Tiktik.DenemeTusu = true;
        Bekle(0.1);
        Tiktik.DenemeFaresi = new Point(r.Left+20, r.Top+20);
        Bekle(0.3);
        de("bosluktan secim kutusu: dusmez", Tur() == 2 && (Hal)G("hal") != Hal.Havada);
        Tiktik.DenemeTusu = false;
        Bekle(0.2);
        Kondur(r);
        C("Basla", Hal.Dur, 60.0);
        S("sure", 1e6);
        var p = System.Diagnostics.Process.GetCurrentProcess();
        p.Refresh();
        var c0 = p.TotalProcessorTime;
        Bekle(12);
        p.Refresh();
        Console.WriteLine("simgede dururken: bir cekirdegin %"+(100*(p.TotalProcessorTime-c0).TotalSeconds/12).ToString("0.00"));
        Console.WriteLine(gecti+"/"+toplam);
    }

    static void Tik2(int sayi)
    {
        var g = (Grid)((Window)G("pencere")).Content;
        foreach(var ev in new[]{ UIElement.MouseLeftButtonDownEvent, UIElement.MouseLeftButtonUpEvent})
        {
            var a = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left){ RoutedEvent = ev};
            var f = typeof(System.Windows.Input.MouseButtonEventArgs).GetField("_count", F);
            f.SetValue(a, sayi);
            g.Children[0].RaiseEvent(a);
            Bekle(0.05);
        }
    }
    static int gec, top_;
    static void De(string ad, bool ok)
    {
        top_++;
        if(ok) gec++;
        Console.WriteLine((ok?"gecti  ":"KALDI  ")+ad+"  hal="+G("hal"));
    }
    static void Hazir()
    {
        Tiktik.DenemeFaresi = new Point(300, 300);
        Tiktik.DenemeTusu = false;
        ((System.Windows.Threading.DispatcherTimer)G("muzikBak")).Stop();
        Bekle(1);
    }
    static void SevDans(Widget w)
    {
        Hazir();
        Func<bool> panel = () => !w.PanelYeri.IsEmpty;
        bool p0 = panel();
        Tik2(1);
        Bekle(0.6);
        De("tek tik paneli kapatir", panel() != p0);
        Bekle(1.2);
        Tik2(1);
        Bekle(0.6);
        De("tek tik paneli acar", panel() == p0);
        Bekle(1);
        Tik2(1);
        Tik2(2);
        Bekle(0.35);
        int kalp = ((Canvas)G("isik")).Children.Count;
        De("cift tik: sevilir, panel ayni ("+kalp+" kalp)", panel() == p0 && (Hal)G("hal") == Hal.Sevil && kalp>0);
        Bekle(4);
        De("kalpler temizlendi", ((Canvas)G("isik")).Children.Count == 0);
        Tik2(1);
        Bekle(0.3);
        Tik2(2);
        Bekle(1.2);
        De("yavas cift tik: panel geri gelir", panel() == p0 && ((Hal)G("hal") == Hal.Sevil));
        Bekle(3);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var rz = new Random(3);
        Func<double> muz = () =>
        {
            double t = sw.Elapsed.TotalSeconds%0.5;
            return 0.25+0.6*Math.Exp(-t/0.06)+rz.NextDouble()*0.05;
        };
        Func<double> kon = () =>
        {
            double t = sw.Elapsed.TotalSeconds;
            return Math.Sin(t*5)>0.1 && Math.Sin(t*1.3)>-0.6?0.4+0.3*rz.NextDouble():0.004;
        };
        var liste = (string[])typeof(Ses).GetField("Muzikci", BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        bool temiz = true;
        foreach(var x in new[]{ "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "wmplayer", "discord"}) if(Array.IndexOf(liste, x) >= 0) temiz = false;
        De("tarayici ve video oynatici listede yok", temiz && Array.IndexOf(liste, "spotify") >= 0);
        Ses.DenemeDuzeyi = muz;
        S("muzik", false);
        C("Basla", Hal.Dur, 60.0);
        Console.WriteLine("su an gercek ses taramasi: "+Ses.Bul());
        if(!Ses.Bul())
        {
            for(int i = 0; i<4; i++)
            {
                C("MuzikBak");
                Bekle(0.3);
            }
            De("muzik programi yokken ses olsa da dans etmez", !(bool)G("muzik") && (Hal)G("hal") != Hal.Dans);
        }
        C("MuzikVar");
        Bekle(0.3);
        De("muzik programi calinca dans eder", (Hal)G("hal") == Hal.Dans);
        S("sure", 1e6);
        int v0 = (int)G("vurusSay");
        var pr = System.Diagnostics.Process.GetCurrentProcess();
        pr.Refresh();
        var c0 = pr.TotalProcessorTime;
        Bekle(10);
        pr.Refresh();
        int v = (int)G("vurusSay")-v0;
        Console.WriteLine("dans yuku: bir cekirdegin %"+(100*(pr.TotalProcessorTime-c0).TotalSeconds/10).ToString("0.0"));
        De("ritim: 10 sn'de "+v+" vurus (beklenen 20)", v >= 18 && v <= 22 && (Hal)G("hal") == Hal.Dans);
        Ses.DenemeDuzeyi = () => 0;
        Bekle(2.2);
        De("muzik susunca durur", (Hal)G("hal") != Hal.Dans && !(bool)G("muzik"));
        Console.WriteLine(gec+"/"+top_);
    }

    static void Yilbasi(Widget w)
    {
        Hazir();
        S("x", 900.0);
        C("Oturt", C("Zemin"));
        C("Basla", Hal.Dur, 60.0);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var bas = new DateTime(2026, 12, 31, 23, 59, 48);
        Tiktik.DenemeSaati = () => bas+sw.Elapsed;
        t.YilbasiBak();
        De("sayac basladi", ((System.Windows.Threading.DispatcherTimer)G("yilbasi")).IsEnabled);
        var yz = (TextBlock)G("yazi");
        string gor = "";
        string son = "";
        while(sw.Elapsed.TotalSeconds<11.6)
        {
            Bekle(0.1);
            if(((UIElement)G("balonYazi")).IsVisible && yz.Text != son)
            {
                son = yz.Text;
                gor += son+" ";
            }
        }
        De("geri sayim: "+gor, gor == "10 9 8 7 6 5 4 3 2 1 ");
        Bekle(1);
        De("tam gece yarisi: "+yz.Text, G("fisek") != null && (Hal)G("hal") == Hal.Kutla && yz.Text == "Mutlu yıllar!");
        var fz = (Fisek)G("fisek");
        var pr = System.Diagnostics.Process.GetCurrentProcess();
        pr.Refresh();
        var c0 = pr.TotalProcessorTime;
        int enc = 0;
        for(int i = 0; i<150; i++)
        {
            Bekle(0.1);
            if(fz.Adet>enc)
            {
                enc = fz.Adet;
                if(enc>70)
                {
                    var r = new RenderTargetBitmap(760, 600, 96, 96, PixelFormats.Pbgra32);
                    var v = new DrawingVisual();
                    using(var d = v.RenderOpen()) d.DrawRectangle(new SolidColorBrush(Color.FromRgb(25, 32, 45)), null, new Rect(0, 0, 760, 600));
                    r.Render(v);
                    r.Render(fz);
                    var e = new PngBitmapEncoder();
                    e.Frames.Add(BitmapFrame.Create(r));
                    using(var f = File.Create(Path.Combine(dir, "fisek.png"))) e.Save(f);
                }
            }
        }
        pr.Refresh();
        Console.WriteLine("fisek yuku: bir cekirdegin %"+(100*(pr.TotalProcessorTime-c0).TotalSeconds/15).ToString("0")+", en cok "+enc+" parca");
        Bekle(8);
        De("bitince pencere kapandi", G("fisek") == null && !((System.Windows.Threading.DispatcherTimer)G("yilbasi")).IsEnabled && !(bool)G("ustte"));
        t.YilbasiBak();
        Bekle(0.5);
        De("ayni gece ikinci kez patlatmaz", G("fisek") == null);
        Console.WriteLine(gec+"/"+top_);
    }
}
