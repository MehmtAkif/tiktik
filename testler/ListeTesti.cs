// Tanıtım, dil, ayarlar, iş ekleme ve silme, gece yarısı.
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

public static class ListeTesti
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
    static System.Globalization.CultureInfo CultureInfo_(){ return System.Globalization.CultureInfo.InstalledUICulture; }
    static void Cek(object p, string ad)
    {
        Bekle(0.35);
        var w = (Window)G(p, "pencere");
        var r = new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth*1.5), (int)Math.Ceiling(w.ActualHeight*1.5), 144, 144, PixelFormats.Pbgra32);
        var v = new DrawingVisual();
        using(var d = v.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 95, 110)), null, new Rect(0, 0, w.ActualWidth, w.ActualHeight));
            d.DrawRectangle(new VisualBrush((Visual)w.Content){ Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w.ActualWidth, w.ActualHeight)}, null, new Rect(0, 0, w.ActualWidth, w.ActualHeight));
        }
        r.Render(v);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(r));
        using(var s = File.Create(Path.Combine(dir, ad+".png"))) e.Save(s);
    }
    static IEnumerable<T> Bul<T>(DependencyObject o) where T:class
    {
        if(o is T) yield return o as T;
        for(int i = 0; i<VisualTreeHelper.GetChildrenCount(o); i++) foreach(var x in Bul<T>(VisualTreeHelper.GetChild(o, i))) yield return x;
    }
    static string Yazilar(Window w)
    {
        return string.Join("|", Bul<TextBlock>((Visual)w.Content).Where(x => x.IsVisible).Select(x => x.Text));
    }
    static void Bas(Window w, string ad)
    {
        var b = Bul<Button>((Visual)w.Content).First(x => (x.Content as string) == ad);
        b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Bekle(0.2);
    }
    static string Menu(Widget w)
    {
        var m = (ContextMenu)C(w, "AyarMenusu");
        return string.Join("|", m.Items.OfType<MenuItem>().Select(x => (string)x.Header));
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
        string bos = Path.Combine(dir, "bos");
        if(Directory.Exists(bos)) Directory.Delete(bos, true);
        Directory.CreateDirectory(bos);
        var w = new Widget(bos);
        w.Goster();
        Bekle(0.5);
        var t = G(w, "tanitim");
        De("bos klasorde tanitim acilir", t != null);
        De("Windows dilinde acildi", Dil.En == (CultureInfo_().TwoLetterISOLanguageName != "tr"));
        De("ayni kare: panel kapali", w.PanelYeri.IsEmpty);
        var tw = (Window)G(t, "pencere");
        var boylar = new List<double>();
        foreach(string dil in new[]{ "tr", "en"})
        {
            w.Ayar.dil = dil;
            w.DilDegisti();
            Bekle(0.3);
            w.Ayar.gorunum = dil == "tr"?"koyu":"acik";
            w.RenkleriKur();
            for(int i = 0; i<4; i++)
            {
                Cek(t, "tanitim-"+dil+"-"+(i+1));
                boylar.Add(tw.ActualHeight);
                if(i<3) Bas(tw, dil == "tr"?"İleri":"Next");
            }
            for(int i = 0; i<3; i++) Bas(tw, dil == "tr"?"Geri":"Back");
        }
        De("sayfa boylari ayni: "+string.Join(" ", boylar.Distinct()), boylar.Distinct().Count() == 1);
        for(int i = 0; i<3; i++) Bas(tw, "Next");
        Bas(tw, "Start");
        Bekle(0.8);
        De("bitince uc is kondu: "+string.Join("|", w.Gorevler.Select(g => g.metin)), w.Gorevler.Count == 3 && w.Gorevler[0].metin == "Tick me off");
        De("panel acildi", !w.PanelYeri.IsEmpty);
        De("ayar dosyasi yazildi", File.ReadAllText(Path.Combine(bos, "ayarlar.json")).Contains("\"dil\":\"en\""));
        w.TanitimAc();
        Bekle(0.2);
        ((Window)G(G(w, "tanitim"), "pencere")).Close();
        Bekle(0.2);
        De("ikinci tanitim is eklemez", w.Gorevler.Count == 3);
        var d = DateTime.Now.Date;
        w.EkleGun("Finish homework #Math", d);
        w.EkleGun("Drink water", d);
        w.EkleGun("Study networks", d);
        w.EkleGun("Paper #Exam "+d.ToString("MMMM d", new System.Globalization.CultureInfo("en-US"))+" 14:15", d);
        De("ingilizce anahtar kelimeler", w.SuBekliyor && w.CalismaGunu && w.GozlukVar);
        Cek(w, "panel-en");
        Console.WriteLine("menu en: "+Menu(w));
        w.Tasi(w.Gorevler[0].id, d, d);
        var hg = w.Gorevler[1];
        w.Degistir(hg.id, delegate(Gorev x)
        {
            x.tekrar = "haftalik";
            x.gunler = new[]{ 1};
        });
        Console.WriteLine("tasima en: "+w.Tasi(hg.id, d.AddDays(1-Widget.HaftaGunu(d)), d.AddDays(3-Widget.HaftaGunu(d))));
        C(w, "TakvimAc");
        Bekle(0.3);
        Cek(G(w, "takvim"), "takvim-en");
        C(w, "AyarlarAc");
        Bekle(0.3);
        Cek(G(w, "ayarlar"), "ayarlar-en");
        var ay = G(w, "ayarlar");
        var aw = (Window)G(ay, "pencere");
        var rb = Bul<RadioButton>((Visual)aw.Content).First(x => (string)x.Content == "Türkçe");
        rb.IsChecked = true;
        Bekle(0.4);
        De("ayardan Turkceye gecti", !Dil.En && Yazilar(aw).Contains("Ayarlar"));
        De("panel Turkce", Yazilar((Window)G(w, "pencere")).Contains("Bugün"));
        De("takvim Turkce", Yazilar((Window)G(G(w, "takvim"), "pencere")).Contains("Bu hafta") || Yazilar((Window)G(G(w, "takvim"), "pencere")).Contains("Pazartesi"));
        rb = Bul<RadioButton>((Visual)aw.Content).First(x => (string)x.Content == "Koyu");
        rb.IsChecked = true;
        Cek(ay, "ayarlar-tr");
        Cek(w, "panel-tr");
        Console.WriteLine("menu tr: "+Menu(w));
        Console.WriteLine("tasima tr: "+w.Tasi(hg.id, d.AddDays(3-Widget.HaftaGunu(d)), d.AddDays(2-Widget.HaftaGunu(d))));
        foreach(var cb in Bul<CheckBox>((Visual)aw.Content).ToList())
        {
            string ad = System.Windows.Automation.AutomationProperties.GetName(cb);
            if(ad.StartsWith("Bilgisayar")) continue;
            bool o = cb.IsChecked == true;
            cb.IsChecked = !o;
            Bekle(0.1);
            string j = File.ReadAllText(Path.Combine(bos, "ayarlar.json"));
            Console.WriteLine(ad+" -> "+(!o)+"  "+j);
            cb.IsChecked = o;
        }
        De("anahtarlar geri alindi", w.Ayar.dolassin && w.Ayar.dans && w.Ayar.hatirlat && !w.Ayar.ustte);
        aw.Close();
        ((Window)G(G(w, "takvim"), "pencere")).Close();
        Bekle(0.3);
        De("kapaninca birakildi", G(w, "ayarlar") == null && G(w, "takvim") == null);
        // dil belirleme ve eslesme
        De("Turkce kelimeler", Dil.SuIsi("4,5 litre SU İÇ") && Dil.CalismaIsi("Ağlar sınavına ÇALIŞ") && !Dil.SuIsi("suya git") && Dil.SinavNotu("Sınav 29 Aralık 14:15", new DateTime(2026, 12, 29)) && !Dil.SinavNotu("Sınav 2 Ocak", new DateTime(2027, 1, 20)) && !Dil.SinavNotu("Sınav 29 Aralık", new DateTime(2027, 1, 2)));
        Dil.Kur("en");
        De("araliklar", Dil.Aralik(new DateTime(2026, 12, 28), new DateTime(2027, 1, 3)) == "December 28 – January 3" && Dil.Aralik(new DateTime(2026, 12, 21), new DateTime(2026, 12, 27)) == "December 21 – 27");
        Dil.Kur("tr");
        De("araliklar tr", Dil.Aralik(new DateTime(2026, 12, 28), new DateTime(2027, 1, 3)) == "28 Aralık – 3 Ocak" && Dil.Aralik(new DateTime(2026, 12, 21), new DateTime(2026, 12, 27)) == "21 – 27 Aralık" && Dil.Her(DayOfWeek.Monday) == "Her pazartesi");
        Dil.Kur("en");
        var kalanIs = new Gorev{ tekrar = "yok", tarih = "2026-12-30" };
        De("Ingilizce dunden kalan", Widget.NeZamandan(kalanIs, new DateTime(2026, 12, 31)) == "from yesterday" && Widget.NeZamandan(kalanIs, new DateTime(2027, 1, 2)) == "waiting for 3 days");
        Dil.Kur("tr");
        De("rutin ve bozuk tarihte bos", Widget.NeZamandan(new Gorev{ tekrar = "hergun", tarih = "2026-12-30" }, new DateTime(2026, 12, 31)) == null && Widget.NeZamandan(new Gorev{ tekrar = "yok", tarih = "?" }, new DateTime(2026, 12, 31)) == null);
        Dil.Kur("windows");
        De("windows dili", Dil.En == (CultureInfo_().TwoLetterISOLanguageName != "tr"));
        // hatalar
        Action<string, string, string> ay2 = (yaz, m, n) =>
        {
            var g = new Gorev();
            Widget.Ayir(yaz, g);
            De("ayir: "+yaz+" -> "+g.metin+" / "+g.not, g.metin == m && g.not == n);
            var g2 = new Gorev();
            Widget.Ayir(Widget.Birlestir(g), g2);
            De("  duzenleyince ayni", g2.metin == m && g2.not == n);
        };
        ay2("Bug #42 düzelt", "Bug #42 düzelt", null);
        ay2("Metni kaydet #Matematik", "Metni kaydet", "Matematik");
        ay2("Bug #42 düzelt #Fizik", "Bug #42 düzelt", "Fizik");
        ay2("Yükle # 18:30", "Yükle", "18:30");
        ay2("Tek #", "Tek", null);
        int once = w.Gorevler.Count;
        string sid = w.Gorevler[2].id, sm = w.Gorevler[2].metin;
        w.Sil(sid);
        Bekle(0.2);
        var gb = (Button)G(w, "geriAl");
        De("silince Geri al gorunur", gb.IsVisible && w.Gorevler.Count == once-1);
        Cek(w, "panel-sil");
        gb.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Bekle(0.2);
        De("geri alinca eski yerinde", w.Gorevler.Count == once && w.Gorevler[2].id == sid && w.Gorevler[2].metin == sm && !gb.IsVisible && File.ReadAllText(Path.Combine(bos, "gorevler.json")).Contains(sid));
        w.GeriAl();
        De("ikinci geri al bir sey yapmaz", w.Gorevler.Count == once);
        w.Sil(sid);
        Bekle(8.5);
        De("8 sn sonra dugme gider", !gb.IsVisible);
        w.GeriAl();
        De("Ctrl+Z yolu hala geri alir", w.Gorevler.Count == once);
        File.WriteAllText(Path.Combine(bos, "yayinlar.json"), "[{\"kanal\":\"A\",\"gunler\":[4],\"saat\":\"00:30, 18:30\"}]");
        Func<DateTime, bool> yk = n =>
        {
            Tiktik.DenemeSaati = () => n;
            C(w, "GunuOku", n.Date);
            return w.YayinYakin;
        };
        // persembe 31 Aralik 2026
        De("gece yarisi yayini", yk(new DateTime(2026, 12, 30, 23, 50, 0)) && yk(new DateTime(2026, 12, 31, 0, 10, 0)) && !yk(new DateTime(2026, 12, 31, 0, 31, 0)) && !yk(new DateTime(2026, 12, 30, 23, 40, 0)) && !yk(new DateTime(2026, 12, 31, 23, 50, 0)));
        De("aksam yayini", yk(new DateTime(2026, 12, 31, 17, 50, 0)) && !yk(new DateTime(2026, 12, 31, 17, 40, 0)) && !yk(new DateTime(2026, 12, 31, 18, 31, 0)) && !yk(new DateTime(2026, 12, 30, 18, 0, 0)));
        Tiktik.DenemeSaati = null;
        // gece yarisi
        {
            string gk = Path.Combine(dir, "gece");
            if(Directory.Exists(gk)) Directory.Delete(gk, true);
            Directory.CreateDirectory(gk);
            File.WriteAllText(Path.Combine(gk, "ayarlar.json"), "{\"dil\":\"tr\"}");
            File.WriteAllText(Path.Combine(gk, "gorevler.json"), "{\"gorevler\":[{\"metin\":\"Kalan\",\"not\":\"Okul\",\"tekrar\":\"yok\",\"tarih\":\"2026-12-30\"},{\"metin\":\"Biten\",\"tekrar\":\"yok\",\"tarih\":\"2026-12-30\",\"bitenler\":[\"2026-12-30\"]},{\"metin\":\"Su\",\"tekrar\":\"hergun\",\"bitenler\":[\"2026-12-30\"]},{\"metin\":\"Yeni\",\"tekrar\":\"yok\",\"tarih\":\"2026-12-31\"}]}");
            DateTime an = new DateTime(2026, 12, 30, 23, 59, 40);
            Tiktik.DenemeSaati = () => an;
            var wg = new Widget(gk);
            wg.Goster();
            Bekle(0.4);
            Func<string> yz = () => Yazilar((Window)G(wg, "pencere"));
            De("ayni gun bir sey yazmaz", !yz().Contains("kaldı") && !yz().Contains("bekliyor"));
            De("23:59 eski gun: "+yz(), yz().Contains("30 Aralık") && yz().Contains("Biten") && !yz().Contains("Yeni|") && yz().Contains("2/3"));
            C(wg, "DakikaBak");
            De("gun donmeden degismez", yz().Contains("30 Aralık"));
            an = new DateTime(2026, 12, 31, 0, 0, 20);
            C(wg, "DakikaBak");
            Bekle(0.5);
            De("00:00 yeni gun: "+yz(), yz().Contains("31 Aralık") && yz().Contains("Kalan") && yz().Contains("Yeni") && !yz().Contains("Biten") && yz().Contains("0/3") && !wg.PanelYeri.IsEmpty);
            De("tasinan iste dunden kaldi yazar, yenide yazmaz", yz().Contains("Okul · dünden kaldı") && yz().Split(new[]{ "dünden kaldı" }, StringSplitOptions.None).Length == 2);
            Cek(wg, "panel-dunden");
            an = new DateTime(2027, 1, 1, 0, 0, 20);
            C(wg, "DakikaBak");
            Bekle(1.2);
            De("yilbasi gecesi: gun doner, fisek patlar", yz().Contains("1 Ocak") && G(G(wg, "tiktik"), "fisek") != null);
            De("ertesi gun sayar", yz().Contains("Okul · 2 gündür bekliyor") && yz().Contains("Yeni|dünden kaldı"));
            ((Tiktik)G(wg, "tiktik")).Kapat();
            Tiktik.DenemeSaati = null;
        }
        typeof(Program).GetMethod("HataYaz", F).Invoke(null, new object[]{ bos, new Exception("deneme hatasi")});
        De("hata dosyaya yazildi", File.ReadAllText(Path.Combine(bos, "hata.txt")).Contains("deneme hatasi"));
        // eski kullanici: listesi olana tanitim gelmez, eski ayar dosyasi okunur
        string eski = Path.Combine(dir, "eski");
        if(Directory.Exists(eski)) Directory.Delete(eski, true);
        Directory.CreateDirectory(eski);
        File.WriteAllText(Path.Combine(eski, "gorevler.json"), "{\"gorevler\":[{\"metin\":\"Bir\"}]}");
        File.WriteAllText(Path.Combine(eski, "ayarlar.json"), "{\"gorunum\":\"koyu\",\"ustte\":false}");
        var w2 = new Widget(eski);
        w2.Goster();
        Bekle(0.5);
        De("eski kullanicida tanitim yok, ayarlar korunur", G(w2, "tanitim") == null && w2.Ayar.gorunum == "koyu" && w2.Ayar.dans && w2.Ayar.hatirlat && w2.Ayar.dil == "windows" && w2.Gorevler.Count == 1);
    }
}
