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
        De("25:00 acilir, 25/5 secili", kutu().Text == "25:00" && secili() == "25 / 5"); De("kayit yokken ozet dugmesi yok", !Yazilar(p).Contains("Bu hafta") && !Yazilar(p).Contains("özet")); Cek(p, "hazir");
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
        Bas(p, "Bırak"); De("birakinca basa doner, haftayi yazar", t.Odak == Tiktik.Asama.Yok && Dugme(p, "Bu hafta 25 dk") != null); Cek(p, "ozet");
        for(int i = 0; i<4; i++){ t.OdakBaslat(); if(i == 3){ Bekle(0.1); De("son turda uzun molayi soyler", Yazilar(p).Contains("4. tur, sonra 15 dakika uzun mola")); } an = an.AddMinutes(26); Bekle(1.3); }
        De("uzun mola", Yazilar(p).Contains("Uzun mola, 4 tur tamam")); Cek(p, "uzun mola"); Bas(p, "Bırak");
        De("ozet saatle", Dugme(p, "Bu hafta 2 saat 5 dk") != null && OdakPenceresi.Uzun(60) == "1 saat" && OdakPenceresi.Kisa(60) == "1 saat" && OdakPenceresi.Uzun(125) == "2 saat 5 dakika" && OdakPenceresi.Kisa(0) == "0 dk");
        // Hafta sayfası (salı 5 Ocak 2027)
        Func<string, StackPanel> sutun = g => Bul<StackPanel>((Visual)p.Content).First(s => AutomationProperties.GetName(s).StartsWith(g+":"));
        Func<string, double> boy = g => ((Border)((Border)sutun(g).Children[0]).Child).Height;
        Action<string, RoutedEvent> fare = (g, o) => sutun(g).RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0){ RoutedEvent = o });
        var kayit = w.OdakKaydi; kayit.Ekle(new DateTime(2027, 1, 4), 10, 250); kayit.Ekle(new DateTime(2026, 12, 29), 2, 50); kayit.Ekle(new DateTime(2026, 12, 17), 0, 7);
        Bas(p, "Bu hafta 2 saat 5 dk"); De("basinca hafta acilir", Yazilar(p).Contains("Bu hafta|") && Yazilar(p).Contains("6 saat 15 dk|15 tur, bugün 2 saat 5 dakika|") && Yazilar(p).Contains("4 – 10 Ocak") && Dugme(p, "Başla") == null); Cek(p, "hafta");
        De("sutunlar oranli, bos gun bos", boy("Pazartesi") == 130 && boy("Salı") == 65 && boy("Çarşamba") == 0 && AutomationProperties.GetName(sutun("Pazartesi")) == "Pazartesi: 4 saat 10 dk, 10 tur");
        fare("Pazartesi", Mouse.MouseEnterEvent); De("fareyle gunun suresi yazar", Yazilar(p).Contains("4 saat 10 dk|Pazartesi, 10 tur|")); Cek(p, "hafta, fareyle"); fare("Pazartesi", Mouse.MouseLeaveEvent); De("fare cekilince hafta geri gelir", Yazilar(p).Contains("6 saat 15 dk|15 tur")); fare("Pazar", Mouse.MouseEnterEvent); De("gelmemis gun tepki vermez", Yazilar(p).Contains("6 saat 15 dk|15 tur"));
        De("ileri kapali", !Dugme(p, "Sonraki hafta").IsEnabled); Bas(p, "Önceki hafta"); De("gecen hafta", Yazilar(p).Contains("Geçen hafta|") && Yazilar(p).Contains("50 dk|2 tur|") && Yazilar(p).Contains("28 Aralık – 3 Ocak")); Bas(p, "Önceki hafta"); De("bos hafta", Yazilar(p).Contains("2 hafta önce|") && Yazilar(p).Contains("0 dk|Odak kaydı yok|")); Cek(p, "bos hafta");
        Bas(p, "Önceki hafta"); De("ilk haftada durur, tursuz hafta", Yazilar(p).Contains("7 dk| |") && !Dugme(p, "Önceki hafta").IsEnabled && Dugme(p, "Sonraki hafta").IsEnabled);
        C(op, "Esc"); De("Esc ana sayfaya doner", Yazilar(p).StartsWith("Odak|") && Dugme(p, "Başla") != null && Dugme(p, "Geri") == null && p.IsVisible); Bas(p, "Bu hafta 6 saat 15 dk"); Bas(p, "Geri"); De("geri dugmesi", Dugme(p, "Başla") != null && kutu().Text == "25:00"); Cek(p, "ana sayfa, ozetli");
        Bas(p, "Bu hafta 6 saat 15 dk"); t.OdakBaslat(); Bekle(0.1); De("sayac baslayinca sayfa kapanir", Yazilar(p).Contains("1. tur") && Dugme(p, "Geri") == null); t.OdakBirak(); Bekle(0.1);
        an = an.AddDays(7); Bas(p, "Mola: uzat"); C(op, "Ciz"); De("yeni haftada eskiye yol kalir", Dugme(p, "Haftalık özet") != null); an = an.AddDays(-7); ay.molaDk = 5;
        p.Close(); Bekle(0.2); De("kapaninca birakilir", G(w, "odakPenceresi") == null);
        t.OdakBaslat(); C(w, "OdakAc"); Bekle(0.3); p = (Window)G(G(w, "odakPenceresi"), "pencere"); De("sayac pencere kapaliyken de isler, acinca gosterir", Yazilar(p).Contains("1. tur")); t.OdakBirak(); Bekle(0.1);
        ay.dil = "en"; ay.gorunum = "acik"; w.RenkleriKur(); w.DilDegisti(); Bekle(0.4); Console.WriteLine(Yazilar(p)); De("Ingilizce", Yazilar(p).Contains("Long break") && Dugme(p, "This week 6 h 15 min") != null && Dugme(p, "Start") != null); Bas(p, "This week 6 h 15 min"); De("Ingilizce hafta", Yazilar(p).Contains("This week|") && Yazilar(p).Contains("15 rounds, today 2 hours 5 minutes") && Yazilar(p).Contains("January 4 – 10")); an = an.AddDays(3); kayit.Ekle(new DateTime(2027, 1, 6), 4, 100); kayit.Ekle(new DateTime(2027, 1, 7), 7, 175); kayit.Ekle(new DateTime(2027, 1, 8), 3, 75); C(G(w, "odakPenceresi"), "Ciz"); De("gun gecince parlak sutun da gecer", ((Border)((Border)sutun("Friday").Children[0]).Child).Opacity == 1 && ((Border)((Border)sutun("Tuesday").Children[0]).Child).Opacity < 1); Cek(p, "hafta, Ingilizce"); Bas(p, "Back"); De("dugme de yenilenir", Dugme(p, "This week 12 h 5 min") != null); Cek(p, "acik, Ingilizce"); an = an.AddDays(-3);
        ay.kiyafet = "Sihirbaz şapkası"; t.Giyin(); Bas(p, "Start"); an = an.AddSeconds(438); Bekle(1.2); Cek(p, "sapkali"); De("Ingilizce tur", Yazilar(p).Contains("Round 1, then a 5-minute break"));
        an = an.AddMinutes(18); Bekle(1.3); De("Ingilizce mola", Yazilar(p).Contains("Break, 1 round done")); Cek(p, "sapkali mola");
        t.OdakBirak(); p.Close(); Bekle(0.1);
        File.WriteAllText(Path.Combine(veri, "odak.json"), "{bozuk"); var k2 = new OdakKaydi(veri); De("bozuk kayit cokertmez", k2.Al(an)[0] == 0 && File.Exists(Path.Combine(veri, "odak.json.bozuk")));
        Sayfa("pomodoro.png", 4); De("resimler", true);
    }
}
