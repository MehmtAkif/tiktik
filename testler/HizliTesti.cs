// Kısayolla iş ekleme: gün sözleri, kutu, kısayol, tam ekran ve kaydedememe.
// G: özel alanı okur, C: özel işlevi çağırır, De: sonucu yazar.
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

public static class HizliTesti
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
    static List<KeyValuePair<string, BitmapSource>> kareler = new List<KeyValuePair<string, BitmapSource>>();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    static void Cek(HizliEkle h, string ad)
    {
        var k = (Grid)((Window)G(h, "pencere")).Content;
        k.UpdateLayout();
        var r = new RenderTargetBitmap(693, 201, 144, 144, PixelFormats.Pbgra32);
        r.Render(k); r.Freeze();
        kareler.Add(new KeyValuePair<string, BitmapSource>(ad, r));
    }
    static void Sayfa(string dosya, int sut)
    {
        int sat = (kareler.Count+sut-1)/sut;
        var v = new DrawingVisual();
        using(var d = v.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x46, 0x5F, 0x6E)), null, new Rect(0, 0, sut*470, sat*150));
            for(int i = 0; i<kareler.Count; i++)
            {
                double x = i%sut*470, y = i/sut*150;
                d.DrawImage(kareler[i].Value, new Rect(x, y+10, 462, 134));
                d.DrawText(new FormattedText(kareler[i].Key, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12, Brushes.White), new Point(x+16, y+4));
            }
        }
        var b = new RenderTargetBitmap(sut*705, sat*225, 144, 144, PixelFormats.Pbgra32);
        b.Render(v);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
        using(var f = File.Create(Path.Combine(dir, dosya))) e.Save(f);
        kareler.Clear();
    }

    [STAThread] public static void Main(string[] a)
    {
        dir = a[0];
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        app.Resources = (ResourceDictionary)Program.XamlOku("Tema.xaml");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Tiktik.DenemeGorunur = true;
        Simgeler.Deneme = new List<Rect>();
        Tiktik.DenemeSaati = () => new DateTime(2027, 1, 6, 14, 0, 0); // çarşamba
        try{ Calis(); } catch(Exception e){ Console.WriteLine("KALDI  "+e); }
        Environment.Exit(0);
    }

    static void Soz(string yazi, string zaman, string kalan)
    {
        string k, z = GunBul.Bul(yazi, new DateTime(2027, 1, 6), out k);
        De("\""+yazi+"\" -> "+(z ?? "yok")+", "+k, z == zaman && k == kalan);
    }

    static void Calis()
    {
        Dil.Kur("tr");
        Soz("yarın mantık çalış", "yarin", "mantık çalış");
        Soz("Yarın mantık çalış", "yarin", "Mantık çalış");
        Soz("YARIN, istanbul bileti al", "yarin", "Istanbul bileti al".Replace("I", "İ"));
        Soz("mantık çalış yarin", "yarin", "mantık çalış");
        Soz("bugün su al", "bugun", "su al");
        Soz("öbür gün berbere git", "t2027-01-08", "berbere git");
        Soz("her gün kitap oku", "hergun", "kitap oku");
        Soz("her salı spor", "h2", "spor");
        Soz("her pazar günü annemi ara", "h7", "annemi ara");
        Soz("cuma ödevi yükle", "t2027-01-08", "ödevi yükle");
        Soz("çarşamba toplantı", "t2027-01-13", "toplantı");
        Soz("salı günü kargo", "t2027-01-12", "kargo");
        Soz("Cuma namazı", "t2027-01-08", "Cuma namazı");
        Soz("pazar alışverişi yap", "t2027-01-10", "pazar alışverişi yap");
        Soz("cumartesi ve pazar koş", null, "cumartesi ve pazar koş");
        Soz("yarınki sınava çalış", null, "yarınki sınava çalış");
        Soz("cumaya kadar bitir", null, "cumaya kadar bitir");
        Soz("yarın", null, "yarın");
        Soz("pazar", null, "pazar");
        Soz("", null, "");
        Soz("study tomorrow", "yarin", "study");
        Soz("call mom on friday", "t2027-01-08", "call mom");
        Soz("every monday gym", "h1", "gym");
        Soz("day after tomorrow dentist", "t2027-01-08", "dentist");

        string veri = Path.Combine(dir, "veri"); Directory.CreateDirectory(veri);
        string dosya = Path.Combine(veri, "gorevler.json");
        File.WriteAllText(Path.Combine(veri, "ayarlar.json"), "{\"dil\":\"tr\",\"gorunum\":\"koyu\",\"kiyafet\":\"yok\",\"karakter\":\"kulakli\"}");
        File.WriteAllText(dosya, "{\"gorevler\":[]}");
        var w = new Widget(veri); w.Goster(); Bekle(0.5);
        var tk = (Tiktik)G(w, "tiktik");
        Func<bool> tikGizli = () => ((UIElement)((Window)G(tk, "pencere")).Content).Visibility == Visibility.Hidden;
        Func<HizliEkle> hz = () => (HizliEkle)G(w, "hizli");
        Action<string> yaz = s => { var t = (TextBox)G(hz(), "yazi"); t.Text = s; t.CaretIndex = s.Length; };
        Func<string> cip = () => (string)((Button)G(hz(), "gun")).Content;
        De("eski ayarda kisayol acik gelir", w.Ayar.kisayol == "bosluk");

        // Kısayol
        var ks = G(w, "kisayol");
        var tutamac = ((System.Windows.Interop.HwndSource)G(ks, "kaynak")).Handle;
        w.Ayar.kisayol = "t"; w.KisayolKur();
        bool alindi = (bool)G(ks, "kayitli");
        De("kisayol alindi ya da dolu dedi", alindi != w.KisayolDolu);
        Tiktik.DenemeTamEkran = true; C(ks, "Bak");
        De("tam ekranda birakir", !(bool)G(ks, "kayitli"));
        SendMessage(tutamac, 0x312, new IntPtr(1), IntPtr.Zero);
        De("tam ekranda kutu acilmaz", hz() == null);
        Tiktik.DenemeTamEkran = false; C(ks, "Bak");
        De("cikinca geri alir", (bool)G(ks, "kayitli") == alindi);
        w.Ayar.kisayol = "yok"; w.KisayolKur();
        De("kapaliyken birakir", !(bool)G(ks, "kayitli") && !w.KisayolDolu);

        // Kutu
        SendMessage(tutamac, 0x312, new IntPtr(1), IntPtr.Zero); Bekle(0.5);
        De("kisayol kutuyu acar, ikinci Tiktik gorunmez", hz() != null && tikGizli());
        var p = (Window)G(hz(), "pencere"); var alan = SystemParameters.WorkArea;
        De("ortada", Math.Abs(p.Left+p.Width/2-alan.Left-alan.Width/2)<2 && p.Top>alan.Top && p.Top+p.Height<alan.Bottom);
        De("bos kutu: Bugun", cip() == "Bugün"); Cek(hz(), "bos");
        C(hz(), "Ekle"); De("bosken Enter bir sey yapmaz", hz() != null && !hz().Eklendi && w.Gorevler.Count == 0);
        yaz("yarın mantık çalış #Okul"); De("gunu anlar", cip() == "Yarın"); Cek(hz(), "yarin");
        C(hz(), "Ekle"); Bekle(0.1);
        var g = w.Gorevler.LastOrDefault();
        De("yarina eklendi, notu durur", g != null && g.metin == "mantık çalış" && g.not == "Okul" && g.tarih == "2027-01-07" && g.tekrar == "yok");
        De("dosyaya yazildi", File.ReadAllText(dosya).Contains("2027-01-07"));
        De("yazisi", ((TextBlock)G(hz(), "sonuc")).Text == "Yarına eklendi: mantık çalış");
        Bekle(0.9); Cek(hz(), "eklendi");
        Bekle(1); De("kendisi kapanir, Tiktik geri gelir", hz() == null && !tikGizli());

        C(w, "HizliAc"); yaz("cuma ödevi yükle"); De("tarihi gosterir", cip() == "8 Ocak Cuma"); Cek(hz(), "cuma");
        S(hz(), "elle", "hergun"); C(hz(), "Guncelle"); De("dugmeden secilince yaziya dokunmaz", cip() == "Her gün" && (string)G(hz(), "kalan") == "cuma ödevi yükle");
        C(hz(), "Ekle"); g = w.Gorevler.Last(); De("secilen gun kullanilir", g.tekrar == "hergun" && g.metin == "cuma ödevi yükle");
        C(w, "HizliAc"); De("eklendikten hemen sonra yeniden acilir", hz() != null && !hz().Eklendi && ((TextBox)G(hz(), "yazi")).Text == "");

        yaz("yarım kalan"); C(G(hz(), "pencere"), "OnDeactivated", EventArgs.Empty); Bekle(0.2);
        De("baska yere tiklayinca kapanir", hz() == null);
        C(w, "HizliAc"); De("yazilan kaybolmaz", ((TextBox)G(hz(), "yazi")).Text == "yarım kalan");
        C(w, "HizliAc"); Bekle(0.1); De("acikken kisayol kapatir", hz() == null && !tikGizli());

        C(w, "HizliAc"); yaz("kilitli"); int once = w.Gorevler.Count;
        using(File.Open(dosya, FileMode.Open, FileAccess.Read, FileShare.None)) C(hz(), "Ekle");
        De("kaydedilemezse soyler, yazi yerinde kalir", !hz().Eklendi && cip() == "Kaydedilemedi" && ((TextBox)G(hz(), "yazi")).Text == "kilitli" && w.Gorevler.Count == once);
        C(hz(), "Ekle"); De("yeniden denenince eklenir", hz().Eklendi && w.Gorevler.Count == once+1);
        hz().Kapat(false);

        // Panelden ekleme eskisi gibi
        ((TextBox)G(w, "yeni")).Text = "Panelden #Not"; S(w, "secim", "h3"); C(w, "Ekle"); g = w.Gorevler.Last();
        De("panelden haftalik is", g.metin == "Panelden" && g.not == "Not" && g.tekrar == "haftalik" && g.gunler[0] == 3 && ((TextBox)G(w, "yeni")).Text == "" && (string)G(w, "secim") == "bugun");

        De("eklendi yazilari", Widget.EklendiYazisi("h2") == "Her salıya eklendi: " && Widget.EklendiYazisi("t2027-01-08") == "Cumaya eklendi: " && Widget.EklendiYazisi("t2027-01-10") == "Pazara eklendi: ");
        Dil.Kur("en"); De("Ingilizce", Widget.EklendiYazisi("h7") == "Added for every Sunday: " && Widget.EklendiYazisi("t2027-01-08") == "Added for Friday: ");
        w.Ayar.gorunum = "acik"; w.RenkleriKur();
        C(w, "HizliAc"); yaz("read a book every day"); Bekle(0.4); De("Ingilizce dugme", cip() == "Every day"); Cek(hz(), "acik tema"); hz().Kapat(false);
        Dil.Kur("tr"); w.Ayar.gorunum = "koyu"; w.RenkleriKur();
        C(w, "HizliAc"); yaz("yarın çok uzun bir iş yazdım bakalım kutuya sığacak mı yoksa taşacak mı"); Bekle(0.4); Cek(hz(), "uzun"); C(hz(), "Ekle"); Bekle(0.9); Cek(hz(), "uzun eklendi"); hz().Kapat(false);
        foreach(var k in new[]{ "Noel şapkası", "Sihirbaz şapkası", "Tavşan kulakları", "Kovboy şapkası" })
        { w.Ayar.kiyafet = k; tk.Giyin(); C(w, "HizliAc"); Bekle(0.4); Cek(hz(), k); hz().Kapat(false); }
        w.GozlukAyarla(true); C(w, "HizliAc"); Bekle(0.4); Cek(hz(), "gozluk"); hz().Kapat(false);
        Sayfa("hizli.png", 2);
        De("resimler", true);
    }
    static void S(object o, string n, object v){ o.GetType().GetField(n, F).SetValue(o, v); }
}
