// Saatli işler: yazıdan saati tanıma, listede gösterme, zille haber verme, erteleme, tam ekran ve kaçırılan saat.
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

public static class SaatTesti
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
                d.DrawImage(k, new Rect(x, y+20+(dosya == "saat-yazma.png" ? boy-22-k.Height : 0), k.Width, k.Height));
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

    static Widget w; static Tiktik t; static string dosya;
    static Hal H{ get{ return (Hal)G(t, "hal"); } }
    static Window Balon{ get{ return (Window)G(t, "zilBalonu"); } }
    static bool Olana(Func<bool> k, double sn){ for(double i = 0; i<sn && !k(); i += 0.1) Bekle(0.1); return k(); }
    static void Saat(int s, int d, int sn = 0){ an = new DateTime(an.Year, an.Month, an.Day, s, d, sn); C(w, "DakikaBak"); }
    static Gorev Is(string ad){ return w.Gorevler.First(g => g.metin == ad); }
    static void Yere(){ var al = (Rect)G(t, "alan"); foreach(var k in new object[][]{ new object[]{ "x", 600.0 }, new object[]{ "y", al.Bottom } }) typeof(Tiktik).GetField((string)k[0], F).SetValue(t, k[1]); C(t, "Oturt", C(t, "YerBul")); C(t, "Basla", Hal.Dur, 30.0); }
    static string Satir(Window p, string ad)
    {
        Bekle(0.1);
        var k = Bul<CheckBox>((Visual)p.Content).First(c => Ad(c) == ad);
        return string.Join("|", Bul<TextBlock>(k).Where(x => x.IsVisible).Select(x => x.Text));
    }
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

    static Button Dg(string ad){ return Bul<Button>(SaatSecici.Icerik).First(b => AutomationProperties.GetName(b) == ad); }
    static void Sec(params string[] l){ foreach(var ad in l){ Dg(ad).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Bekle(0.1); } }
    static void SecCek(string ad)
    {
        Bekle(0.2); var x = SaatSecici.Icerik; x.UpdateLayout();
        var r = new RenderTargetBitmap((int)((x.ActualWidth+2)*1.5), (int)((x.ActualHeight+10)*1.5), 144, 144, PixelFormats.Pbgra32); r.Render(x); r.Freeze(); kareler.Add(new KeyValuePair<string, BitmapSource>(ad, r));
    }

    static void Yazilislar()
    {
        string hata = "";
        Action<string, string, string> b = (yazi, saat, kalan) => { string k, z = SaatBul.Bul(yazi, out k); if(z != saat || k != (kalan ?? yazi)) hata += " ["+yazi+" > "+z+" / "+k+"]"; };
        b("ders çalış 18:00", "18:00", "ders çalış"); b("ders çalış saat 18", "18:00", "ders çalış"); b("18.30 ders çalış", "18:30", "ders çalış"); b("Ders çalış Saat 9", "09:00", "Ders çalış");
        b("toplantı 9:05'te", "09:05", "toplantı"); b("toplantı 18:00’de Ahmet ile", "18:00", "toplantı Ahmet ile"); b("saat 18.30'da maç", "18:30", "maç"); b("film 21:15.", "21:15", "film");
        b("call mom at 6pm", "18:00", "call mom"); b("6:30 pm gym", "18:30", "gym"); b("gym 12am", "00:00", "gym"); b("meet at 18:00", "18:00", "meet");
        De("saat yazilislari", hata == ""); if(hata != "") Console.WriteLine(hata); hata = "";
        foreach(var y in new[]{ "18:00", "su iç 4.50", "2 saat 20 dakika çalış", "yarım saat 5 soru çöz", "saat 25", "maç 24:10", "ders 18:00-19:00", "ders 18:00 - 19:00", "ilaç 09:00 21:00", "18:00'e kadar yükle", "ödevi 18:00 kadar yükle", "10.50 lira öde", "bölüm 3.2", "20 saat 30 dk", "saat tamircisi", "look at it", "v 10.12 sürümü", "oran 3:2", "", "14.30.15 logu" }) b(y, null, null);
        De("emin olmadigina dokunmaz", hata == ""); if(hata != "") Console.WriteLine(hata);
        De("ekler", string.Join(" ", new[]{ "18:00", "20:30", "09:05", "10:00", "13:40", "00:00", "21:00", "19:00", "15:50" }.Select(s => SaatBul.Ekli(s).Substring(5))) == "'de 'da 'te 'da 'ta 'da 'de 'da 'de");
        var g = new Gorev(); Widget.Yaz("Ders çalış 18:00 #Okul", g); De("not ayri kalir, gidip gelir", g.metin == "Ders çalış" && g.saat == "18:00" && g.not == "Okul" && Widget.Birlestir(g) == "Ders çalış #Okul");
        Widget.Yaz("Ders çalış #Okul 19:00", g); De("notun sonundaki saat", g.saat == "19:00" && g.not == "Okul"); Widget.Yaz("Yükle # 18:30", g); De("not yalniz saatse nottur", g.saat == null && g.not == "18:30");
    }

    static void Calis()
    {
        Yazilislar();
        string veri = Path.Combine(dir, "veri"); Directory.CreateDirectory(veri); dosya = Path.Combine(veri, "gorevler.json");
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"yok\",\"karakter\":\"kulakli\",\"dolassin\":false}");
        File.WriteAllText(dosya, "{\"gorevler\":[{\"id\":\"a\",\"metin\":\"Ödevi bitir\",\"not\":\"Okul\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"},{\"id\":\"k\",\"metin\":\"Kargoyu al\",\"saat\":\"13:00\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-05\"},{\"id\":\"d\",\"metin\":\"Dünkü iş\",\"saat\":\"12:00\",\"tekrar\":\"yok\",\"tarih\":\"2027-01-04\"}]}");
        w = new Widget(veri); w.Goster(); t = w.Maskot; Yere();
        var p = (Window)G(w, "pencere"); var yeni = (TextBox)G(w, "yeni");

        De("kacirilan saat acilista bir kez soylenir", Olana(() => Balon != null && H == Hal.Hatirlat, 4) && Yazilar(Balon).Contains("13:00 geçti|Kargoyu al") && !Yazilar(Balon).Contains("iş daha")); Sahne("kacirilmis");
        De("dunden kalanin saati calmaz, altinda yazar", Satir(p, "Dünkü iş").Contains("dünden kaldı · 12:00") && Is("Dünkü iş").haber == null);
        Bas(Balon, "Tamam"); De("Tamam susturur, is durur", Balon == null && !t.ZilVar && H != Hal.Hatirlat && Is("Kargoyu al").haber == "2027-01-05" && Is("Kargoyu al").bitenler.Count == 0 && File.ReadAllText(dosya).Contains("\"haber\":\"2027-01-05\""));
        C(w, "DakikaBak"); Bekle(0.2); De("bir daha calmaz", !t.ZilVar);

        yeni.Text = "Ders çalış"; Bekle(0.1); De("saat ekle dugmesi gorunur", Yazilar(p).Contains("Saat ekle") && Dugme(p, "Saat ekle") != null && Dugme(p, "Saati kaldır") == null); Cek(p, "saat ekle");
        Bas(p, "Saat ekle"); De("secici acilir, once saat ister", SaatSecici.Acik && string.Join("|", Bul<TextBlock>(SaatSecici.Icerik).Select(x => x.Text)).Contains("Saat seç") && !Dg("Dakika 30").IsEnabled && !Dg("Saat tamam").IsEnabled); SecCek("secici bos");
        Sec("Saat 18"); De("saat secilince satira yazar", Yazilar(p).Contains("18:00'de haber verir") && SaatSecici.Acik); Sec("Dakika 30"); De("dakika", Yazilar(p).Contains("18:30'da haber verir") && yeni.Text == "Ders çalış"); SecCek("secici dolu"); Cek(p, "secilmis");
        Sec("Saat tamam"); De("Tamam kapatir, saat kalir", !SaatSecici.Acik && Yazilar(p).Contains("18:30'da haber verir")); Bas(p, "Saati kaldır"); De("carpi kaldirir, dugme geri gelir", Yazilar(p).Contains("Saat ekle"));
        yeni.Text = "Ders çalış 18:00 #Okul"; Bas(p, "Saati değiştir"); De("yazilan saat secili gelir", (string)Dg("Saat 18").Tag == "secili" && (string)Dg("Dakika 00").Tag == "secili"); Sec("Saat 19"); De("secince yazidaki saatin yerine gecer", yeni.Text == "Ders çalış #Okul" && Yazilar(p).Contains("19:00'da haber verir")); Sec("Seçilen saati kaldır"); De("seciciden kaldirma", !SaatSecici.Acik && Yazilar(p).Contains("Saat ekle"));
        Bekle(0.3); Bas(p, "Saat ekle"); Sec("Saat 21", "Dakika 15", "Saat tamam"); yeni.Text = "Deneme işi"; C(w, "Ekle"); De("secilen saatle eklenir, sonraki ise kalmaz", Is("Deneme işi").saat == "21:15" && (yeni.Text = "x") == "x" && Yazilar(p).Contains("Saat ekle")); w.Sil(Is("Deneme işi").id);
        yeni.Text = "Ders çalış 18:00"; Bekle(0.1); De("yazarken saati soyler", Yazilar(p).Contains("18:00'de haber verir") && Dugme(p, "Saati kaldır") != null); Cek(p, "yazarken");
        C(w, "Ekle"); De("saatiyle eklenir, listede sagda ve ustte", Is("Ders çalış").saat == "18:00" && Satir(p, "Ders çalış") == "18:00|Ders çalış" && !Yazilar(p).Contains("haber verir") && yeni.Text == "");
        De("siralama", string.Join(",", Bul<CheckBox>((Visual)p.Content).Select(Ad)) == "Kargoyu al,Ders çalış,Ödevi bitir,Dünkü iş"); De("gecen saat yazar", Satir(p, "Kargoyu al") == "13:00 geçti|Kargoyu al"); Cek(p, "liste");
        yeni.Text = "Film 19:00"; Bekle(0.1); Bas(p, "Saati kaldır"); De("carpi satiri kaldirir", Dugme(p, "Saati kaldır") == null); C(w, "Ekle"); De("kaldirilan saat yazida kalir", Is("Film 19:00").saat == null);
        w.Sil(Is("Film 19:00").id);
        yeni.Text = "Erken iş 09:00"; Bekle(0.1); De("gecmis saati soyler", Yazilar(p).Contains("09:00 bugün geçti, haber vermez")); C(w, "Ekle"); Bekle(0.2); De("gecmis saatli yeni is hemen calmaz", !t.ZilVar && Is("Erken iş").haber == "2027-01-05"); w.Sil(Is("Erken iş").id);

        // Saati gelince
        Saat(17, 59); Bekle(0.2); De("bir dakika once susar", !t.ZilVar); an = new DateTime(2027, 1, 5, 17, 59, 59); C(w, "ZilBak"); an = an.AddSeconds(1);
        De("tam vaktinde calar", Olana(() => Balon != null && H == Hal.Hatirlat, 2.5) && Yazilar(Balon).StartsWith("18:00|Ders çalış|")); Sahne("haber");
        De("balon basinin ustunde, ekranin icinde", Balon.Top+Balon.ActualHeight <= (double)G(t, "y")-30 && Math.Abs(Balon.Left+Balon.ActualWidth/2-(double)G(t, "x")) < 2 && (bool)G(t, "ustte"));
        Bas(Balon, "10 dk sonra"); De("erteler", Balon == null && Is("Ders çalış").haber == "2027-01-05 18:10" && Yazilar((Window)G(t, "pencere")).Contains("10 dakika sonra")); Saat(18, 9); De("erken soylemez", !t.ZilVar);
        Saat(18, 10); De("on dakika sonra yine soyler", Olana(() => Balon != null, 2) && Yazilar(Balon).StartsWith("18:00|Ders çalış"));
        Saat(18, 16); De("bes dakika gecince gecti yazar", Olana(() => Balon != null && Yazilar(Balon).StartsWith("18:00 geçti"), 2));
        Bul<CheckBox>((Visual)p.Content).First(k => Ad(k) == "Ders çalış").IsChecked = true; Bekle(0.3); De("tik atinca susar, sevinir", Balon == null && !t.ZilVar && H == Hal.Kutla); De("biten iste gecti yazmaz", Satir(p, "Ders çalış") == "18:00|Ders çalış");

        // Tam ekran, iki iş, tutma, odak
        w.YeniIs("Birinci 19:00", "bugun"); w.YeniIs("İkincisi çok uzun adı olan bir iş, bir satıra sığmaz ve taşmadan iki satırda biter, kalanı kesilir 19:00", "bugun"); Tiktik.DenemeTamEkran = true; Saat(19, 0); Bekle(1.3);
        De("tam ekranda susar", t.ZilVar && Balon == null && !(bool)G(t, "ustte") && !(bool)G(t, "zilSesi")); Tiktik.DenemeTamEkran = false; De("cikinca soyler, ikisini birden", Olana(() => Balon != null, 2.5) && Yazilar(Balon).Contains("Birinci|ve 1 iş daha")); Sahne("iki is");
        Tiktik.DenemeTamEkran = true; De("calarken oyun acilirsa cekilir", Olana(() => Balon == null, 2) && !(bool)G(t, "ustte")); Tiktik.DenemeTamEkran = false; Olana(() => Balon != null, 2.5);
        C(t, "Dus"); De("havadayken balon yok, inince geri gelir", Balon == null && Olana(() => Balon != null && H == Hal.Hatirlat, 4));
        Bas(Balon, "Tamam"); De("Tamam ikisini de susturur", !t.ZilVar && w.Gorevler.Count(g => g.haber == "2027-01-05" && g.saat == "19:00") == 2);
        t.OdakBaslat(); Bekle(0.3); w.YeniIs("Odakta 19:10", "bugun"); Saat(19, 10); De("odakta da soyler, sayac isler", Olana(() => Balon != null, 2.5) && H == Hal.Hatirlat && t.Odak == Tiktik.Asama.Calisma && !t.OdakDurdu && ((UIElement)G(t, "balonYazi")).Visibility != Visibility.Visible);
        Bas(Balon, "Tamam"); De("sonra masasina doner", Olana(() => H == Hal.Odak && Yazilar((Window)G(t, "pencere")).Contains("15:00"), 4)); t.OdakBirak(); Bekle(0.1);
        w.YeniIs(new string('a', 30)+" uzun uzun uzun uzun uzun uzun uzun uzun uzun iş adı bu 19:20", "bugun"); Saat(19, 20); Olana(() => Balon != null, 7); Sahne("uzun ad"); De("uzun ad balonu buyutmez", Balon.ActualWidth <= 280 && Balon.ActualHeight < 150);
        typeof(Tiktik).GetField("y", F).SetValue(t, ((Rect)G(t, "alan")).Top+60); C(t, "ZilBalonYeri", Balon); De("yukarida yer yoksa alta gecer", Balon.Top >= ((Rect)G(t, "alan")).Top+59); typeof(Tiktik).GetField("x", F).SetValue(t, ((Rect)G(t, "alan")).Right-20); C(t, "ZilBalonYeri", Balon); De("kenardan tasmaz", Balon.Left+Balon.ActualWidth <= ((Rect)G(t, "alan")).Right+1); Bas(Balon, "Tamam"); Yere();

        // Düzenleme, rutin, taşıma
        Action<string, string> sec = (id, ad) => { ((ContextMenu)C(w, "IsMenusu", id, (Grid)VisualTreeHelper.GetParent(Bul<CheckBox>((Visual)p.Content).First(k => Ad(k) == w.Gorevler.First(g => g.id == id).metin)))).Items.OfType<MenuItem>().First(m => (string)m.Header == ad).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Bekle(0.3); };
        Func<TextBox> duz = () => Bul<TextBox>((Visual)p.Content).First(x => Ad(x) == "Düzenle");
        sec("a", "Saat ver…"); De("menuden secici acilir", SaatSecici.Acik && string.Join("|", Bul<TextBlock>(SaatSecici.Icerik).Select(x => x.Text)).Contains("Saat seç")); Sec("Saat 21", "Dakika 30"); De("bitmeden kaydetmez", Is("Ödevi bitir").saat == null); Sec("Saat tamam"); Bekle(0.1); De("saat verildi", Is("Ödevi bitir").saat == "21:30" && Is("Ödevi bitir").not == "Okul" && File.ReadAllText(dosya).Contains("21:30"));
        sec("a", "Saati değiştir…"); De("eski saat secili gelir", (string)Dg("Saat 21").Tag == "secili"); Sec("Saat 22", "Dakika 00", "Saat tamam"); Bekle(0.1); De("degisti", Is("Ödevi bitir").saat == "22:00");
        sec("a", "Saati değiştir…"); Sec("Seçilen saati kaldır"); Bekle(0.1); De("menuden kaldirma", Is("Ödevi bitir").saat == null);
        sec("a", "Düzenle"); De("duzenlerken saat dugmede, yazida degil", duz().Text == "Ödevi bitir #Okul" && Dugme(p, "Saat ekle") != null); duz().Text = "Ödevi bitir 22:10 #Okul"; Bekle(0.1); De("duzenlerken yazinca tanir", Yazilar(p).Contains("22:10'da haber verir")); Cek(p, "duzenle"); Tus(duz(), Key.Enter); De("duzenleme kaydeder", Is("Ödevi bitir").saat == "22:10" && Is("Ödevi bitir").not == "Okul");
        sec("a", "Düzenle"); Tus(duz(), Key.Enter); De("dokunmadan kaydedince saat kalir", Is("Ödevi bitir").saat == "22:10"); sec("a", "Düzenle"); Bas(p, "Saati kaldır"); Tus(duz(), Key.Enter); De("duzenlerken carpi saati siler", Is("Ödevi bitir").saat == null && Is("Ödevi bitir").not == "Okul");
        w.YeniIs("Film 19:00", "bugun", ""); var fid = Is("Film 19:00").id; sec(fid, "Düzenle"); De("addaki saat saat sayilmaz", Dugme(p, "Saat ekle") != null); Bas(p, "Saat ekle"); Sec("Saat 23", "Saat tamam"); Tus(duz(), Key.Enter); De("ada dokunmadan saat verilir", Is("Film 19:00").saat == "23:00"); sec(fid, "Düzenle"); Tus(duz(), Key.Enter); De("yeniden duzenlenince bozulmaz", Is("Film 19:00").saat == "23:00"); w.Sil(fid);
        Bas(p, "+ Rutin ekle"); var rk = (RutinKutusu)G(w, "rutin"); Bul<TextBox>(rk).First().Text = "Spor yap"; Bas(p, "Saat ekle"); Sec("Saat 20", "Dakika 30", "Saat tamam"); Bas(p, "Her gün"); Bas(p, "Her salı"); Bas(p, "Her cuma"); De("rutinde saat", Yazilar(p).Contains("20:30'da haber verir")); Cek(p, "rutin"); Bas(p, "Ekle"); De("saatli rutin", Is("Spor yap").saat == "20:30" && Is("Spor yap").tekrar == "haftalik");
        Saat(20, 30); Olana(() => Balon != null, 2.5); Bas(Balon, "Tamam"); an = new DateTime(2027, 1, 8, 20, 30, 0); C(w, "DakikaBak"); De("rutin oteki gununde yine calar", Olana(() => Balon != null && Yazilar(Balon).StartsWith("20:30|Spor yap"), 3)); Bas(Balon, "Tamam");
        Saat(23, 55); w.YeniIs("Gece işi 23:56", "bugun"); Saat(23, 56); Olana(() => Balon != null, 2.5); Bas(Balon, "10 dk sonra"); De("erteleme gunu asmaz", Is("Gece işi").haber == "2027-01-08 23:59"); Saat(23, 59); Olana(() => Balon != null, 2.5); Bas(Balon, "10 dk sonra"); De("gun biterken erteleme susturur", !t.ZilVar && Is("Gece işi").haber == "2027-01-08");
        an = new DateTime(2027, 1, 9, 10, 0, 0); C(w, "DakikaBak"); w.YeniIs("Yarınki 09:00", "yarin"); De("yarinin saati gecmis sayilmaz", Is("Yarınki").haber == null && Is("Yarınki").tarih == "2027-01-10"); w.Tasi(Is("Yarınki").id, an.Date.AddDays(1), an.Date); Bekle(0.1); De("bugune tasininca hemen calmaz", !t.ZilVar && Is("Yarınki").haber == "2027-01-09");

        // Takvim ve kısayol kutusu
        C(w, "TakvimAc"); Bekle(0.4); var tk = (Window)G(G(w, "takvim"), "pencere"); De("takvimde saat", Yazilar(tk).Contains("Yarınki|09:00"));
        Bas(tk, "Ekle: "+Dil.TamGun(new DateTime(2027, 1, 10))); Bekle(0.3); var tb = Bul<TextBox>((Visual)tk.Content).First(); tb.Text = "Maç"; Bas(tk, "Saat ekle"); Sec("Saat 16", "Saat tamam"); De("takvimde de saat secilir", Yazilar(tk).Contains("16:00")); Cek(tk, "takvim"); Tus(tb, Key.Enter); De("takvimden saatli eklenir", Is("Maç").saat == "16:00" && Is("Maç").tarih == "2027-01-10"); w.Sil(Is("Maç").id); tk.Close(); Bekle(0.2);
        C(w, "HizliAc"); Bekle(0.3); var hz = G(w, "hizli"); var hp = (Window)G(hz, "pencere"); var hy = (TextBox)G(hz, "yazi"); hy.Text = "yarın diş randevusu"; Bekle(0.1); De("hizli kutuda saat ekle", Dugme(hp, "Saat ekle") != null); Cek(hp, "kisayol bos");
        Bas(hp, "Saat ekle"); Sec("Saat 15", "Dakika 30", "Saat tamam"); De("hizli kutuda saat ve gun", Dugme(hp, "Saati değiştir: 15:30") != null && Yazilar(hp).Contains("Yarın") && (string)G(hz, "kalan") == "diş randevusu"); Cek(hp, "kisayol"); hy.Text = ""; De("bosalinca saat de sifirlanir", Dugme(hp, "Saat ekle") != null);
        foreach(var y in new[]{ "yarın diş randevusu 15:30", "15:30 yarın diş randevusu", "yarın 15.30 diş randevusu", "diş randevusu yarın 15:30" }){ hy.Text = y; De("sira fark etmez: "+y, (string)G(hz, "kalan") == "diş randevusu" && (string)G(hz, "gecerliSaat") == "15:30" && (string)G(hz, "zaman") == "yarin"); }
        foreach(var y in new[]{ "yarın diş randevusu 15:30", "yarın 15.30 diş randevusu" }){ hy.Text = ""; hy.Text = y; C(hz, "SaatSec", "16:45"); De("secilen yazilani gecer: "+y, (string)G(hz, "kalan") == "diş randevusu" && (string)G(hz, "gecerliSaat") == "16:45" && (string)G(hz, "zaman") == "yarin"); }
        hy.Text = ""; hy.Text = "yarın diş randevusu 15:30"; C(hz, "SaatSec", new object[]{ null }); De("hizli kutuda kaldirma", (string)G(hz, "gecerliSaat") == null && (string)G(hz, "kalan") == "diş randevusu 15:30" && (string)G(hz, "zaman") == "yarin"); hy.Text = ""; hy.Text = "yarın diş randevusu 15:30"; C(hz, "Ekle"); De("hizli ekleme", Is("diş randevusu").saat == "15:30" && Is("diş randevusu").tarih == "2027-01-10" && ((TextBlock)G(hz, "sonuc")).Text == "Yarına eklendi: diş randevusu, 15:30"); Bekle(1.8);

        w.Ayar.dil = "en"; w.Ayar.gorunum = "acik"; w.Ayar.kiyafet = "Sihirbaz şapkası"; w.RenkleriKur(); w.DilDegisti(); t.Giyin(); w.YeniIs("Call mom at 6pm", "bugun"); yeni.Text = "gym 7:30pm"; Bekle(0.2); De("Ingilizce", Yazilar(p).Contains("Reminds you at 19:30")); Cek(p, "Ingilizce"); Bas(p, "Change the time"); SecCek("secici Ingilizce"); SaatSecici.Kapat(); yeni.Clear();
        Saat(18, 0); De("Ingilizce balon", Olana(() => Balon != null, 2.5) && Dugme(Balon, "OK") != null && Dugme(Balon, "In 10 min") != null); Sahne("Ingilizce, sapkali");
        var son = kareler.Where(k => new[]{ "kacirilmis", "haber", "iki is", "uzun ad", "Ingilizce, sapkali" }.Contains(k.Key)).ToList(); var obur = kareler.Except(son).ToList();
        kareler = obur; Sayfa("saat-yazma.png", 4); kareler = son; Sayfa("saat-haber.png", 3);
        C(t, "Kapat"); De("kapaninca balon da kapanir", Balon == null && !((DispatcherTimer)G(t, "zilNobet")).IsEnabled);
    }
}
