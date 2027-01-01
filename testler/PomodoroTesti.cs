// Odak penceresi: süreleri ayarlama, tur, ara, mola ve günün özeti.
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

public static class PomodoroTesti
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
        string veri = Path.Combine(dir, "veri"); Directory.CreateDirectory(veri);
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"yok\",\"karakter\":\"kulakli\",\"dolassin\":false}");
        File.WriteAllText(Path.Combine(veri, "gorevler.json"), "{\"gorevler\":[{\"id\":\"a\",\"metin\":\"Su iç\",\"tekrar\":\"hergun\"},{\"id\":\"b\",\"metin\":\"Fizik çalış\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"},{\"id\":\"c\",\"metin\":\"Çok uzun adı olan bir ödevin bütün sorularını baştan sona çöz ve kontrol et\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"}]}");
        var w = new Widget(veri); w.Goster(); Bekle(0.5);
        var ay = w.Ayar; var t = w.Maskot;
        C(w, "OdakAc"); Bekle(0.3);
        var op = G(w, "odakPenceresi"); var p = (Window)G(op, "pencere");
        Func<TextBox> kutu = () => Bul<TextBox>((Visual)p.Content).First();
        Func<string> secili = () => string.Join(",", Bul<Button>((Visual)p.Content).Where(b => (b.Tag as string) == "secili").Select(b => b.Content as string));
        De("25:00 acilir, 25/5 secili", kutu().Text == "25:00" && secili() == "25 / 5"); De("bos gunde ozet yok", !Yazilar(p).Contains("Bugün")); Cek(p, "hazir");
        Bas(p, "Çalışmayı uzat"); De("arti bes dakika ekler, hazir secim kalkar", kutu().Text == "30:00" && secili() == "" && ay.odakDk == 30);
        Bas(p, "50 dakika çalışma, 10 dakika mola"); De("hazir secim ikisini degistirir", ay.odakDk == 50 && ay.molaDk == 10 && secili() == "50 / 10" && Yazilar(p).Contains("10 dk"));
        kutu().Focus(); Bekle(0.1); De("tiklayinca yalniz dakika", kutu().Text == "50" && kutu().SelectedText == "50");
        kutu().Text = "37"; Tus(kutu(), Key.Enter); De("yazilan dakika gecerli", ay.odakDk == 37 && kutu().Text == "37:00");
        kutu().Focus(); kutu().Text = "99"; Tus(kutu(), Key.Escape); De("Esc yaziyi birakir, pencere kalir", ay.odakDk == 37 && kutu().Text == "37:00" && p.IsVisible);
        foreach(var x in new[]{ "0", "", "abc" }){ kutu().Focus(); kutu().Text = x; Keyboard.ClearFocus(); Bekle(0.05); De("anlamsiz sure eskisini bozmaz: "+x, ay.odakDk == 37 && kutu().Text == "37:00"); }
        kutu().Focus(); kutu().Text = "999"; Keyboard.ClearFocus(); De("en cok 180", ay.odakDk == 180 && kutu().Text == "180:00"); Cek(p, "en uzun");
        De("adimlar", string.Join(",", new[]{ 1, 9, 10, 27, 180 }.Select(d => OdakPenceresi.Adim(d, 1)+"/"+OdakPenceresi.Adim(d, -1))) == "2/1,10/8,15/9,30/25,180/175");
        Bas(p, "25 dakika çalışma, 5 dakika mola"); Bas(p, "Mola: kısalt"); Bas(p, "Uzun mola: uzat"); De("molalar ayarlanir", ay.molaDk == 4 && ay.uzunMolaDk == 20 && secili() == "");
        De("dosyaya yazildi", File.ReadAllText(Path.Combine(veri, "ayarlar.json")).Contains("\"uzunMolaDk\":20")); ay.uzunMolaDk = 15; Bas(p, "25 dakika çalışma, 5 dakika mola");

        De("hangi is diye sormaz", !Yazilar(p).Contains("Ne üzerinde"));
        Bas(p, "Başla"); De("calismaya gecer", t.Odak == Tiktik.Asama.Calisma && Yazilar(p).Contains("25:00|1. tur, sonra 5 dakika mola"));
        an = an.AddSeconds(438); Bekle(1.2); De("sure pencerede azalir", Yazilar(p).Contains("17:42")); Cek(p, "calisirken");
        Bas(p, "Duraklat"); an = an.AddHours(1); Bekle(1.2); De("arada sure durur", t.OdakDurdu && Yazilar(p).Contains("17:42|Ara verdin") && Dugme(p, "Devam et") != null); Cek(p, "ara");
        Bas(p, "Devam et"); De("kaldigi yerden", !t.OdakDurdu && t.OdakKalan == 17*60+42);
        an = an.AddSeconds(18*60); Bekle(1.3); De("molaya kendisi gecer, is sormaz", t.Odak == Tiktik.Asama.Mola && Yazilar(p).Contains("Mola, 1 tur tamam") && !Yazilar(p).Contains("bitti mi")); Cek(p, "molada");
        an = an.AddMinutes(6); Bekle(1.3); De("mola bitince bekler", t.Odak == Tiktik.Asama.Bekleme && Yazilar(p).Contains("25:00|Mola bitti")); Cek(p, "mola bitti");
        Bas(p, "Sıradaki tur"); De("siradaki tur", t.Tur == 1 && Yazilar(p).Contains("2. tur")); Cek(p, "ikinci tur");
        Bas(p, "Bırak"); De("birakinca basa doner, gunun ozeti yazar", t.Odak == Tiktik.Asama.Yok && Yazilar(p).Contains("Bugün 1 tur, 25 dakika")); Cek(p, "ozet");
        for(int i = 0; i<4; i++){ t.OdakBaslat(); if(i == 3){ Bekle(0.1); De("son turda uzun molayi soyler", Yazilar(p).Contains("4. tur, sonra 15 dakika uzun mola")); } an = an.AddMinutes(26); Bekle(1.3); }
        De("uzun mola", Yazilar(p).Contains("Uzun mola, 4 tur tamam")); Cek(p, "uzun mola"); Bas(p, "Bırak");
        De("ozet saatle", Yazilar(p).Contains("Bugün 5 tur, 2 saat 5 dakika") && OdakPenceresi.Ozet(0, 60) == "Bugün 1 saat");
        p.Close(); Bekle(0.2); De("kapaninca birakilir", G(w, "odakPenceresi") == null);
        t.OdakBaslat(); C(w, "OdakAc"); Bekle(0.3); p = (Window)G(G(w, "odakPenceresi"), "pencere"); De("sayac pencere kapaliyken de isler, acinca gosterir", Yazilar(p).Contains("1. tur")); t.OdakBirak(); Bekle(0.1);
        ay.dil = "en"; ay.gorunum = "acik"; w.RenkleriKur(); w.DilDegisti(); Bekle(0.4); Console.WriteLine(Yazilar(p)); De("Ingilizce", Yazilar(p).Contains("Long break") && Yazilar(p).Contains("Today: 5 rounds, 2 hours 5 minutes") && Dugme(p, "Start") != null); Cek(p, "acik, Ingilizce");
        ay.kiyafet = "Sihirbaz şapkası"; t.Giyin(); Bas(p, "Start"); an = an.AddSeconds(438); Bekle(1.2); Cek(p, "sapkali"); De("Ingilizce tur", Yazilar(p).Contains("Round 1, then a 5-minute break"));
        an = an.AddMinutes(18); Bekle(1.3); De("Ingilizce mola", Yazilar(p).Contains("Break, 1 round done")); Cek(p, "sapkali mola");
        t.OdakBirak(); p.Close(); Bekle(0.1);
        File.WriteAllText(Path.Combine(veri, "odak.json"), "{bozuk"); var k2 = new OdakKaydi(veri); De("bozuk kayit cokertmez", k2.Al(an)[0] == 0 && File.Exists(Path.Combine(veri, "odak.json.bozuk")));
        Sayfa("pomodoro.png", 4); De("resimler", true);
    }
}
