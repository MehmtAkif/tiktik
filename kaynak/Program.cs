// Tiktik: masaüstünün sağ altında duran küçük yapılacaklar listesi.
// Windows'la gelen derleyiciyle derlenir (C# 5), kurulum gerektirmez: derle.bat
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path = System.IO.Path;

public class Gorev
{
    public string id { get; set; }
    public string metin { get; set; }
    public string not { get; set; }          // altta soluk yazı: proje adı, sınav saati
    public string tekrar { get; set; }       // "yok", "hergun", "haftalik"
    public int[] gunler { get; set; }        // haftalık için 1 = pazartesi ... 7 = pazar
    public string tarih { get; set; }        // tek seferlik iş hangi günden itibaren görünsün
    public List<string> bitenler { get; set; } // tik atılan günler
    public string saat { get; set; }         // "18:00": o saatte haber verir
    public string haber { get; set; }        // "2027-01-05" o günün haberi alındı, "2027-01-05 18:10" o saate ertelendi
}

public class Dosya { public List<Gorev> gorevler { get; set; } }

/// Kanalların düzenli yayın günleri (yayinlar.json). 1 = pazartesi ... 7 = pazar.
public class Yayin
{
    public string kanal { get; set; }
    public int[] gunler { get; set; }
    public string saat { get; set; }
}

public class Ayar
{
    public string gorunum { get; set; }      // "windows", "acik", "koyu"
    public bool ustte { get; set; }
    public bool dolassin { get; set; }       // Tiktik gezsin mi
    public string dil { get; set; }          // "windows", "tr", "en"
    public bool dans { get; set; }           // müzikte dans etsin mi
    public bool hatirlat { get; set; }       // su ve esneme hatırlatsın mı
    public string tiktikRengi { get; set; }  // Karakter.Renkler'deki anahtar
    public string ad { get; set; }           // kullanıcının verdiği ad; boşsa Tiktik
    public string kiyafet { get; set; }      // "" her gün değişir, "yok" çıplak, yoksa Kiyafet.Ad
    public int odakDk { get; set; }          // odak sayacı, dakika
    public int molaDk { get; set; }
    public int uzunMolaDk { get; set; }
    public bool odakSes { get; set; }        // süre bitince ses çalsın mı
    public int kostumBitki { get; set; }     // haberi verilen son kostümün bitki sayısı (Kostum.cs)
    public string sonKart { get; set; }      // görülen son hafta kartının pazartesisi
    public string kisayol { get; set; }      // hızlı iş ekleme: "bosluk" (Ctrl+Shift+Boşluk), "t" (Alt+Shift+T) ya da "yok"
    public Ayar() { kisayol = "bosluk"; gorunum = dil = "windows"; dolassin = dans = hatirlat = true; tiktikRengi = "lila"; ad = kiyafet = ""; odakDk = 25; molaDk = 5; uzunMolaDk = 15; odakSes = true; }
}

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Deneme için: Tiktik.exe --veri <klasör>
        string klasor = VeriKlasoru();
        int i = Array.IndexOf(args, "--veri");
        bool deneme = i >= 0 && i + 1 < args.Length;
        if (deneme) klasor = Directory.CreateDirectory(args[i + 1]).FullName;

        bool ilk;
        using (new Mutex(true, deneme ? "GunlukWidgetDeneme" + klasor.GetHashCode() : "GunlukWidget", out ilk))
        {
            if (!ilk) return;
            // Arkada yormasın: ekran kartı hiç kullanılmaz, öncelik oyunların altında kalır.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            var app = new Application();
            app.Resources = (ResourceDictionary)XamlOku("Tema.xaml");
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
            {
                HataYaz(klasor, e.Exception);
                e.Handled = ++hataSayisi <= 5; // tek bir aksaklık programı kapatmasın; üst üste geliyorsa kapansın
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { HataYaz(klasor, e.ExceptionObject); };
            if (!deneme) Widget.AcilisOnar(Widget.KisayolYolu(), Process.GetCurrentProcess().MainModule.FileName);
            var w = new Widget(klasor);
            w.Goster();
            app.Run();
        }
    }

    static int hataSayisi;

    /// Hatayı listenin yanındaki hata.txt dosyasına yazar.
    static void HataYaz(string klasor, object hata)
    {
        try
        {
            string yol = Path.Combine(klasor, "hata.txt");
            if (File.Exists(yol) && new FileInfo(yol).Length > 200000) File.Delete(yol);
            File.AppendAllText(yol, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + hata + "\r\n\r\n", Encoding.UTF8);
        }
        catch { }
    }

    /// Liste programın yanındaysa oradan okunur. Yeni kullanıcıda AppData altında durur; program klasörüne yazma izni olmayabilir.
    static string VeriKlasoru()
    {
        string yan = AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(yan, "gorevler.json")) || File.Exists(Path.Combine(yan, "ayarlar.json"))) return yan;
        return Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tiktik")).FullName;
    }

    public static object XamlOku(string ad)
    {
        using (var s = typeof(Program).Assembly.GetManifestResourceStream(ad))
            return XamlReader.Load(s);
    }
}

public partial class Widget
{

    internal readonly string Klasor;
    readonly string dosyaYolu, ayarYolu, yayinYolu;
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    List<Gorev> gorevler = new List<Gorev>();
    DateTime okunanZaman = DateTime.MinValue;
    bool dosyaBozuk;
    Ayar ayar = new Ayar();
    DateTime cizilenGun;
    string secim = "bugun"; // yeni işin zamanı: bugun, yarin, hergun, h1..h7

    Window pencere;
    IntPtr hwnd;
    bool kapaniyor;
    StackPanel liste;
    TextBlock gunYazi, tarihYazi, yayinYazi, ipucu;
    TextBox yeni;
    Button geriAl;
    Panel zamanlar;
    readonly DispatcherTimer bildirim = new DispatcherTimer();
    FileSystemWatcher izleyici;

    Grid panel;
    ScaleTransform panelOlcek;
    Tiktik tiktik;
    bool acik = true;

    public Widget(string klasor)
    {
        Klasor = klasor;
        dosyaYolu = Path.Combine(klasor, "gorevler.json");
        yayinYolu = Path.Combine(klasor, "yayinlar.json");
        ayarYolu = Path.Combine(klasor, "ayarlar.json");
        try { ayar = json.Deserialize<Ayar>(File.ReadAllText(ayarYolu, Encoding.UTF8)) ?? new Ayar(); } catch { }
        Dil.Kur(ayar.dil);
        bahce = new Bahce(klasor);
        OdakKaydi = new OdakKaydi(klasor);
        ilkAcilis = !File.Exists(dosyaYolu) && !File.Exists(ayarYolu);

        izleyici = new FileSystemWatcher(klasor, "gorevler.json");
        izleyici.Changed += DosyaDegisti; izleyici.Created += DosyaDegisti; izleyici.Renamed += DosyaDegisti;
        izleyici.EnableRaisingEvents = true;

        bildirim.Tick += delegate { BildirimiKapat(); };
        zilSaat.Tick += delegate { ZilBak(); };
        var saat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        saat.Tick += delegate { DakikaBak(); };
        saat.Start();

        SystemEvents.UserPreferenceChanged += delegate { Sonra(delegate { RenkleriKur(); Yerlestir(); }); };
        SystemEvents.DisplaySettingsChanged += delegate { Sonra(delegate { Yerlestir(); if (tiktik != null) tiktik.EkranDegisti(); }); };
    }

    /// Dakikada bir: gün değiştiyse ya da dosya yenilendiyse listeyi tazeler.
    void DakikaBak()
    {
        bool yeniGun = Bugun() != cizilenGun;
        if (Yukle() || yeniGun) Tazele(yeniGun);
        ZilBak();
        KostumBak();
        if (tiktik != null) tiktik.YilbasiBak();
        if (tiktik != null && KartVar && ayar.sonKart != Anahtar(HaftaKarti.Hafta(Tiktik.Simdi()))) tiktik.ZarfGetir();
    }

    internal static DateTime Bugun() { return Tiktik.Simdi().Date; }
    internal static string Anahtar(DateTime g) { return g.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    internal static int HaftaGunu(DateTime g) { return g.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)g.DayOfWeek; }
    void Sonra(Action a) { Application.Current.Dispatcher.BeginInvoke(a); }

    // ---------- veri ----------

    void DosyaDegisti(object s, FileSystemEventArgs e)
    {
        Sonra(delegate { if (Yukle()) Tazele(false); });
    }

    /// Dosya son okumadan beri değiştiyse yeniden okur; değişiklik varsa true döner.
    bool Yukle()
    {
        if (!File.Exists(dosyaYolu)) return false;
        DateTime z = File.GetLastWriteTimeUtc(dosyaYolu);
        if (z == okunanZaman) return false;
        try
        {
            var d = json.Deserialize<Dosya>(File.ReadAllText(dosyaYolu, Encoding.UTF8));
            if (d == null || d.gorevler == null) throw new InvalidDataException();
            gorevler = d.gorevler.Where(g => g != null && !string.IsNullOrWhiteSpace(g.metin)).ToList();
            dosyaBozuk = false;
            okunanZaman = z;
        }
        catch (IOException) { return false; }   // o an yazılıyor, bir sonraki turda okunur
        catch { okunanZaman = z; bool once = dosyaBozuk; dosyaBozuk = true; return !once; }

        bool eksik = false;
        foreach (var g in gorevler)
        {
            if (string.IsNullOrEmpty(g.id)) { g.id = YeniId(); eksik = true; }
            if (g.bitenler == null) g.bitenler = new List<string>();
            if (string.IsNullOrEmpty(g.tekrar)) g.tekrar = "yok";
            if (g.tekrar == "yok" && string.IsNullOrEmpty(g.tarih)) { g.tarih = Anahtar(Bugun()); eksik = true; }
        }
        if (eksik) Kaydet();
        return true;
    }

    static string YeniId() { return Guid.NewGuid().ToString("N").Substring(0, 8); }

    bool Kaydet()
    {
        try
        {
            if (dosyaBozuk) // okunamayan dosyanın üstüne yazma, kenara kopyala
            {
                File.Copy(dosyaYolu, dosyaYolu + ".bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                dosyaBozuk = false;
            }
            var sb = new StringBuilder("{\n  \"gorevler\": [\n");
            for (int i = 0; i < gorevler.Count; i++)
                sb.Append("    ").Append(json.Serialize(gorevler[i])).Append(i + 1 < gorevler.Count ? ",\n" : "\n");
            sb.Append("  ]\n}\n");
            string gecici = dosyaYolu + ".tmp";
            File.WriteAllText(gecici, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(dosyaYolu)) File.Replace(gecici, dosyaYolu, null); else File.Move(gecici, dosyaYolu);
            okunanZaman = File.GetLastWriteTimeUtc(dosyaYolu);
            return true;
        }
        catch (Exception) { Bildir(Dil.T("Kaydedilemedi", "Could not save")); return false; }
    }

    /// Diskteki son hâli alıp tek işi değiştirir; dışarıdan yapılan ekleme ezilmez.
    internal bool Degistir(string id, Action<Gorev> is_)
    {
        Yukle();
        var g = gorevler.FirstOrDefault(x => x.id == id);
        if (g == null) return false;
        is_(g);
        return Kaydet();
    }

    internal List<Yayin> Yayinlar()
    {
        try
        {
            if (File.Exists(yayinYolu))
                return json.Deserialize<List<Yayin>>(File.ReadAllText(yayinYolu, Encoding.UTF8)).Where(y => y.gunler != null).OrderBy(y => y.saat).ToList();
        }
        catch { }
        return new List<Yayin>();
    }

    /// O gün çıkacak videolar; her gün olanlar takvimin altında ayrıca yazar.
    internal static List<string> GununYayinlari(List<Yayin> hepsi, DateTime gun)
    {
        return hepsi.Where(y => y.gunler.Length < 7 && y.gunler.Contains(HaftaGunu(gun))).Select(y => y.kanal + " " + y.saat).ToList();
    }

    internal List<Gorev> Gorevler { get { return gorevler; } }

    Gorev silinen; int silinenYer;

    internal void Sil(string id)
    {
        Yukle();
        int i = gorevler.FindIndex(x => x.id == id);
        if (i < 0) return;
        silinen = gorevler[i]; silinenYer = i;
        gorevler.RemoveAt(i);
        Kaydet();
        Ciz();
        Bildir(Dil.T("Silindi: ", "Deleted: ") + silinen.metin, 8);
        geriAl.Visibility = Visibility.Visible;
    }

    /// Son silinen işi eski yerine koyar.
    internal void GeriAl()
    {
        if (silinen == null) return;
        Yukle();
        gorevler.Insert(Math.Min(silinenYer, gorevler.Count), silinen);
        silinen = null;
        Kaydet();
        Ciz();
        BildirimiKapat();
    }

    internal void EkleGun(string metin, DateTime gun, string saat = null)
    {
        Yukle();
        var g = new Gorev { id = YeniId(), bitenler = new List<string>(), tekrar = "yok", tarih = Anahtar(gun) };
        Yaz(metin, g, saat);
        SaatBul.GecmisiSustur(g, Tiktik.Simdi());
        gorevler.Add(g);
        Kaydet();
        Ciz();
    }

    /// Tek seferlik işin tarihini, haftalık işin haftadaki gününü değiştirir. Gösterilecek mesajı döner.
    internal string Tasi(string id, DateTime eski, DateTime yeniGun)
    {
        string mesaj = null;
        Degistir(id, delegate(Gorev g)
        {
            if (g.tekrar == "haftalik")
            {
                g.gunler = g.gunler.Where(x => x != HaftaGunu(eski)).Concat(new[] { HaftaGunu(yeniGun) }).Distinct().OrderBy(x => x).ToArray();
                mesaj = g.metin + ": " + Dil.T("artık ", "now ") + Dil.Her(yeniGun.DayOfWeek).Substring(0, 1).ToLowerInvariant() + Dil.Her(yeniGun.DayOfWeek).Substring(1) + ".";
            }
            else g.tarih = Anahtar(yeniGun);
            if (yeniGun == Bugun()) SaatBul.GecmisiSustur(g, Tiktik.Simdi());
        });
        Ciz();
        return mesaj;
    }

    static bool Gorunur(Gorev g, DateTime gun)
    {
        if (g.tekrar == "hergun") return true;
        if (g.tekrar == "haftalik") return g.gunler != null && g.gunler.Contains(HaftaGunu(gun));
        string a = Anahtar(gun);
        if (string.CompareOrdinal(g.tarih, a) > 0) return false;
        return g.bitenler.Count == 0 || g.bitenler.Contains(a); // bitmeyen ertesi güne kalır
    }

    /// Önceki günlerden taşınan tek seferlik işin altında yazar; o gün eklenende ve tekrarlayanda boştur.
    internal static string NeZamandan(Gorev g, DateTime gun)
    {
        DateTime t;
        if (g.tekrar != "yok" || !DateTime.TryParseExact(g.tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return null;
        int fark = (gun.Date - t).Days;
        if (fark < 1) return null;
        return fark == 1 ? Dil.T("dünden kaldı", "from yesterday") : Dil.T(fark + " gündür bekliyor", "waiting for " + fark + " days");
    }

    // ---------- saatli işler ----------

    readonly DispatcherTimer zilSaat = new DispatcherTimer();   // yalnız son dakikada, tam vaktinde çalsın diye
    readonly List<Action> saatYazilari = new List<Action>();    // listedeki "18:00", geçince "18:00 geçti" olur
    List<string> calanlar = new List<string>();

    /// Saati gelen iş varsa Tiktik'e haber verdirir. Dakikada bir ve liste her değiştiğinde bakılır.
    void ZilBak()
    {
        zilSaat.Stop();
        foreach (var y in saatYazilari) y();
        if (tiktik == null) return;
        DateTime n = Tiktik.Simdi(), gun = n.Date;
        var l = gorevler.Where(g => Gorunur(g, gun) && !Bitti(g, gun)).Select(g => new { g, an = SaatBul.Haber(g, gun) }).Where(x => x.an.HasValue).OrderBy(x => x.an.Value).ToList();
        var calan = l.Where(x => x.an <= n).ToList();
        calanlar = calan.Select(x => x.g.id).ToList();
        if (calan.Count == 0) tiktik.ZilSus();
        else
        {
            var ilk = calan[0]; int daha = calan.Count - 1;
            tiktik.ZilCal(n - ilk.an.Value > TimeSpan.FromMinutes(5) ? Dil.Gecti(ilk.g.saat) : ilk.g.saat, ilk.g.metin, daha == 0 ? null : Dil.T("ve " + daha + " iş daha", "and " + daha + " more"), string.Join(",", calanlar.OrderBy(x => x)));
        }
        var sonra = l.FirstOrDefault(x => x.an > n);
        if (sonra == null || sonra.an.Value - n > TimeSpan.FromSeconds(65)) return;
        zilSaat.Interval = sonra.an.Value - n + TimeSpan.FromMilliseconds(40);
        zilSaat.Start();
    }

    internal void ZilTamam() { ZilYaz(Anahtar(Bugun())); }

    /// On dakika sonraya bırakır. Gün bitiyorsa 23:59'u geçmez; o da geçtiyse erteleyemez.
    internal bool ZilErtele()
    {
        DateTime n = Tiktik.Simdi(), yeni = n.AddMinutes(10), son = n.Date.AddMinutes(24 * 60 - 1);
        if (yeni > son) yeni = son;
        ZilYaz(Anahtar(n) + (yeni > n ? " " + yeni.ToString("HH:mm", CultureInfo.InvariantCulture) : ""));
        return yeni > n;
    }

    void ZilYaz(string haber)
    {
        var l = calanlar;
        Yukle();
        foreach (var g in gorevler.Where(x => l.Contains(x.id))) g.haber = haber;
        Kaydet();
        ZilBak();
    }

    static bool Bitti(Gorev g, DateTime gun) { return g.bitenler.Contains(Anahtar(gun)); }

    // ---------- görünüm ----------

    public void Goster()
    {
        pencere = (Window)Program.XamlOku("Pencere.xaml");
        liste = (StackPanel)pencere.FindName("Liste");
        gunYazi = (TextBlock)pencere.FindName("Gun");
        tarihYazi = (TextBlock)pencere.FindName("Tarih");
        yayinYazi = (TextBlock)pencere.FindName("Yayin");
        ipucu = (TextBlock)pencere.FindName("Ipucu");
        yeni = (TextBox)pencere.FindName("Yeni");
        zamanlar = (Panel)pencere.FindName("Zamanlar");
        geriAl = (Button)pencere.FindName("GeriAl");
        geriAl.Click += delegate { GeriAl(); };
        var menu = (Button)pencere.FindName("Menu");

        panel = (Grid)pencere.FindName("Panel");
        panelOlcek = (ScaleTransform)pencere.FindName("PanelOlcek");
        ((Button)pencere.FindName("Kucult")).Click += delegate { AcKapa(false, true); };
        panel.SizeChanged += delegate { PanelMerkezi(); if (tiktik != null) tiktik.PanelDegisti(); };
        ((Button)pencere.FindName("Hafta")).Click += delegate { TakvimAc(); };
        ((Button)pencere.FindName("Haftam")).Click += delegate { HaftamAc(); };
        menu.Click += delegate { Ac(AyarMenusu(), menu); };
        zamanlar.IsKeyboardFocusWithinChanged += delegate { Sonra(YeniGuncelle); };
        yeni.TextChanged += delegate { YeniGuncelle(); };
        yeni.GotKeyboardFocus += delegate { BildirimiKapat(); YeniGuncelle(); };
        yeni.LostKeyboardFocus += delegate { Sonra(YeniGuncelle); }; // o an düğmelerden birine basılıyor olabilir
        yeni.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Ekle();
            else if (e.Key == Key.Escape) { yeni.Clear(); Keyboard.ClearFocus(); }
        };
        pencere.SourceInitialized += delegate { PencereyiHazirla(); };
        pencere.Closed += delegate
        {
            // Explorer yeniden başlarsa Windows pencereyi de kapatır; o durumda yeniden aç.
            if (kapaniyor) return;
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += delegate { t.Stop(); Goster(); };
            t.Start();
        };

        RenkleriKur();
        MetinleriKur();
        Yukle();
        YeniGuncelle();
        Ciz();
        Yerlestir();
        AcKapa(Kalan() > 0, false);
        pencere.Show();
        if (tiktik != null) tiktik.Kapat();
        tiktik = new Tiktik(this);
        tiktik.Goster();
        Say();
        BellegiBirak();
        if (ilkAcilis) TanitimAc();
        if (kisayol == null) kisayol = new Kisayol(HizliAc);
        KisayolKur();
    }

    // ---------- hızlı iş ekleme ----------

    Kisayol kisayol;
    HizliEkle hizli;

    internal bool KisayolDolu { get { return kisayol.Dolu; } }
    internal void KisayolKur() { kisayol.Kur(ayar.kisayol); }

    /// Kısayola basılınca açar; açıkken basılırsa kapatır.
    void HizliAc()
    {
        if (hizli != null) { bool eklendi = hizli.Eklendi; hizli.Kapat(!eklendi); if (!eklendi) return; }
        hizli = new HizliEkle(this, tiktik, delegate { hizli = null; tiktik.Sakla(false); });
        tiktik.Sakla(true);
        hizli.Goster();
    }

    static string YeniIsYazisi { get { return Dil.T("Yeni iş ekle", "Add a task"); } }

    /// Paneldeki değişmeyen yazılar; açılışta ve dil değişince.
    void MetinleriKur()
    {
        BildirimiKapat();
        geriAl.Content = Dil.T("Geri al", "Undo");
        AutomationProperties.SetName(yeni, Dil.T("Yeni iş", "New task"));
        ZamanlariKur();
        AutomationProperties.SetName((Button)pencere.FindName("Menu"), Dil.T("Menü", "Menu"));
        IpucuVer((Button)pencere.FindName("Hafta"), Dil.T("Haftalık takvim", "Weekly calendar"));
        IpucuVer((Button)pencere.FindName("Haftam"), Dil.T("Haftam", "My week"));
        IpucuVer((Button)pencere.FindName("Kucult"), Dil.T("Küçült", "Minimize"));
    }

    internal static void IpucuVer(FrameworkElement e, string s) { e.ToolTip = s; AutomationProperties.SetName(e, s); }

    // ---------- ayarlar ve tanıtım ----------

    internal Ayar Ayar { get { return ayar; } }
    AyarPenceresi ayarlar;
    Tanitim tanitim;
    Gardirop gardirop;
    bool ilkAcilis;

    void AyarlarAc()
    {
        if (ayarlar == null) ayarlar = new AyarPenceresi(this, delegate { ayarlar = null; BellegiBirak(); });
        ayarlar.Goster();
    }

    internal void GardiropAc()
    {
        if (gardirop == null) gardirop = new Gardirop(this, delegate { gardirop = null; BellegiBirak(); });
        gardirop.Goster();
    }

    internal void TanitimAc()
    {
        if (tanitim == null) tanitim = new Tanitim(this, TanitimBitti);
        tanitim.Goster();
    }

    /// İlk açılışta listeye denenecek üç iş koyar; boş bir panelle başlanmasın.
    void TanitimBitti()
    {
        tanitim = null;
        BellegiBirak();
        if (!ilkAcilis) return;
        ilkAcilis = false;
        AyarKaydet();
        Yukle();
        if (gorevler.Count > 0) return;
        foreach (var s in new[] { Dil.T("Bana tik at", "Tick me off"), Dil.T(Adi + " ile oyna: tut ve fırlat", "Grab " + Adi + " and throw it"), Dil.T("İlk işini yaz", "Write your first task") })
            gorevler.Add(new Gorev { id = YeniId(), metin = s, tekrar = "yok", tarih = Anahtar(Bugun()), bitenler = new List<string>() });
        Kaydet();
        Tazele(false);
    }

    internal void DilDegisti()
    {
        Dil.Kur(ayar.dil);
        AyarKaydet();
        MetinleriKur();
        YeniGuncelle();
        Ciz();
        if (takvim != null) takvim.MetinleriKur();
        // Seçilen düğme kendi olayı içinde silinmesin diye bir sonraki turda
        Sonra(delegate { if (ayarlar != null) ayarlar.Ciz(); if (tanitim != null) tanitim.Ciz(); if (gardirop != null) gardirop.Ciz(); if (bahcePenceresi != null) bahcePenceresi.Ciz(); if (haftaKarti != null) haftaKarti.Ciz(); if (odakPenceresi != null) odakPenceresi.Ciz(); if (tiktik != null) { tiktik.ZilBalonKapat(); tiktik.KostumBalonKapat(); } ZilBak(); });
    }

    internal void TiktikGorunusu()
    {
        AyarKaydet();
        if (tiktik != null) tiktik.Giyin();
    }

    internal void Ciz()
    {
        DateTime gun = Bugun();
        cizilenGun = gun;
        if (tiktik != null && gun != giyilenGun) { giyilenGun = gun; tiktik.Giyin(); }
        GunuOku(gun);
        gunYazi.Text = Dil.GunAdi(gun);
        rutinOdakta = rutin != null && rutin.Yaziyor;
        liste.Children.Clear(); saatYazilari.Clear();

        var yayinlar = Yayinlar();
        var yayin = GununYayinlari(yayinlar, gun);
        string ne = Dil.T("Bugün yayın: ", "Out today: ");
        if (yayin.Count == 0) { yayin = GununYayinlari(yayinlar, gun.AddDays(1)); ne = Dil.T("Yarın yayın: ", "Out tomorrow: "); }
        yayinYazi.Text = ne + string.Join(", ", yayin);
        yayinYazi.Visibility = yayin.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        var bugunku = gorevler.Where(g => Gorunur(g, gun)).OrderBy(g => SaatBul.Gunun(g, gun) ?? "99", StringComparer.Ordinal).ToList(); // saatliler sırasıyla üstte
        Bolum(Dil.T("Bugün", "Today"), bugunku.Where(g => g.tekrar == "yok"), gun);
        if (dosyaBozuk) liste.Children.Add(Yazi(Dil.T("gorevler.json okunamadı", "Could not read gorevler.json"), 12, "Vurgu", new Thickness(8, 8, 8, 4)));
        else if (bugunku.Count == 0) liste.Children.Add(Yazi(Dil.T("Bugün için bir şey yok.", "Nothing for today."), 13, "Soluk", new Thickness(8, 8, 8, 4)));
        RutinBolumu(bugunku.Where(g => g.tekrar != "yok"), gun);
        Say();
    }

    int Kalan() { return gorevler.Count(g => Gorunur(g, cizilenGun) && !Bitti(g, cizilenGun)); }

    /// Gün değişince ya da dosya dışarıdan değişince: iş varsa panel açılır, yoksa küçülür.
    void Tazele(bool yeniGun)
    {
        int once = yeniGun ? 0 : sonKalan;
        Ciz();
        if (Kalan() > once) AcKapa(true, true);
        else if (yeniGun && Kalan() == 0) AcKapa(false, true);
    }

    int sonKalan;
    Takvim takvim;

    void TakvimAc()
    {
        if (takvim == null) takvim = new Takvim(this, delegate { takvim = null; BellegiBirak(); });
        takvim.Goster();
    }

    Bahce bahce;
    internal Bahce Bahcesi { get { return bahce; } }
    BahcePenceresi bahcePenceresi;

    HaftaKarti haftaKarti;
    bool KartVar { get { return HaftaKarti.Var(bahce, HaftaKarti.Hafta(Tiktik.Simdi())); } }

    internal void KartAc()
    {
        if (KartVar) KartGoster(HaftaKarti.Hafta(Tiktik.Simdi()));
        KartGoruldu();
    }

    /// İçinde olunan haftanın kartı, her an açılır. Pazar akşamı zarftaki kart da budur.
    void HaftamAc()
    {
        KartGoster(BuHafta);
        if (BuHafta == HaftaKarti.Hafta(Tiktik.Simdi())) KartGoruldu();
    }

    static DateTime BuHafta { get { return Bugun().AddDays(1 - HaftaGunu(Bugun())); } }

    void KartGoster(DateTime pazartesi)
    {
        if (haftaKarti == null) haftaKarti = new HaftaKarti(this, bahce, delegate { haftaKarti = null; BellegiBirak(); });
        haftaKarti.Goster(pazartesi);
    }

    internal void KartGoruldu()
    {
        ayar.sonKart = Anahtar(HaftaKarti.Hafta(Tiktik.Simdi()));
        AyarKaydet();
        tiktik.ZarfBirak();
    }

    DateTime sulananGun; int sulanan;   // o gün sulanan en büyük aşama
    int BugunAsama(DateTime gun) { var k = bahce.Al(gun); return k == null ? 0 : k.Asama; }

    void BahceAc()
    {
        if (bahcePenceresi == null) bahcePenceresi = new BahcePenceresi(this, bahce, delegate { bahcePenceresi = null; BellegiBirak(); });
        bahcePenceresi.Goster();
    }

    internal System.Windows.Controls.Canvas TiktikKuklasi(out Action<double, double, bool> poz) { return tiktik.Kukla(out poz); }

    void Say(bool geriAlindi = false)
    {
        var b = gorevler.Where(g => Gorunur(g, cizilenGun)).ToList();
        int biten = b.Count(g => Bitti(g, cizilenGun));
        string t = Dil.GunAy(cizilenGun);
        if (b.Count > 0) t += biten == b.Count ? "  ·  " + Dil.T("hepsi bitti", "all done") : "  ·  " + biten + "/" + b.Count;
        tarihYazi.Text = t;
        if (!dosyaBozuk) bahce.Yaz(cizilenGun, biten, b.Count, geriAlindi, gorevler);
        if (bahcePenceresi != null) bahcePenceresi.Ciz();
        if (haftaKarti != null) haftaKarti.Ciz();
        sonKalan = Kalan();
        if (takvim != null) takvim.Tazele();
        IpucuYaz();
        ZilBak();
        KostumBak();
    }

    internal string Adi { get { return AdTemizle(ayar.ad) ?? "Tiktik"; } }
    internal const int AdBoyu = 12; // kartpostalın puluna sığsın

    /// Boş ad null olur.
    static string AdTemizle(string s)
    {
        s = new string((s ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (s.Length > AdBoyu) s = s.Substring(0, char.IsHighSurrogate(s[AdBoyu - 1]) ? AdBoyu - 1 : AdBoyu).Trim();
        return s == "" ? null : s;
    }

    internal void AdVer(string s)
    {
        ayar.ad = AdTemizle(s) ?? "";
        AyarKaydet();
        IpucuYaz();
        if (haftaKarti != null) haftaKarti.Ciz();
    }

    void IpucuYaz()
    {
        if (tiktik != null) tiktik.Ipucu(Adi + ": " + (sonKalan > 0 ? sonKalan + Dil.T(" iş kaldı", sonKalan == 1 ? " task left" : " tasks left") : Dil.T("bugünlük bir şey kalmadı", "nothing left for today")));
    }

    internal static TextBlock Yazi(string metin, double boy, string renk, Thickness bosluk)
    {
        var t = new TextBlock { Text = metin, FontSize = boy, Margin = bosluk, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(TextBlock.ForegroundProperty, renk);
        return t;
    }

    void Bolum(string baslik, IEnumerable<Gorev> isler, DateTime gun)
    {
        var l = isler.ToList();
        if (l.Count == 0) return;
        liste.Children.Add(Yazi(baslik, 11.5, "Soluk", new Thickness(8, 8, 8, 3)));
        foreach (var g in l) liste.Children.Add(Satir(g, gun));
    }

    // ---------- rutinler ----------

    RutinKutusu rutin;

    /// Başlığı ve ekleme düğmesi, o gün rutin olmasa da görünür. Açık kutu liste yenilenince yazısıyla yerinde kalır.
    void RutinBolumu(IEnumerable<Gorev> isler, DateTime gun)
    {
        var bas = new DockPanel { Margin = new Thickness(8, 6, 4, 1), LastChildFill = false };
        var t = Yazi(Dil.T("Rutin", "Routine"), 11.5, "Soluk", new Thickness(0)); t.VerticalAlignment = VerticalAlignment.Center;
        bas.Children.Add(t);
        if (rutin == null)
        {
            var d = new Button { Content = Dil.T("+ Rutin ekle", "+ Add a routine"), FontWeight = FontWeights.SemiBold, Padding = new Thickness(7, 2, 7, 3) };
            d.SetResourceReference(FrameworkElement.StyleProperty, "SadeDugme");
            d.SetResourceReference(Control.ForegroundProperty, "Vurgu");
            d.Click += delegate { RutinAc(null, null); };
            DockPanel.SetDock(d, Dock.Right);
            bas.Children.Add(d);
        }
        liste.Children.Add(bas);
        if (rutin != null)
        {
            liste.Children.Add(rutin);
            if (rutinOdakta) Sonra(delegate { if (rutin != null) rutin.Odaklan(); });
            rutinOdakta = false;
        }
        foreach (var g in isler) liste.Children.Add(Satir(g, gun));
    }

    bool rutinOdakta;

    /// id verilirse o iş rutine çevrilir ya da günleri değişir, verilmezse yeni rutindir.
    void RutinAc(string id, string yazi, string saat = null)
    {
        var g = id == null ? null : gorevler.FirstOrDefault(x => x.id == id);
        rutin = new RutinKutusu(g, g == null ? yazi : Birlestir(g), g == null ? saat : g.saat, delegate(string s, string z, string sa) { return RutinKaydet(id, s, z, sa); }, delegate { rutin = null; Ciz(); });
        Ciz();
        Sonra(delegate { if (rutin != null) rutin.Odaklan(); });
    }

    bool RutinKaydet(string id, string s, string zaman, string saat)
    {
        var onceki = rutin; rutin = null;
        Gorev g = null;
        if (id == null) g = YeniIs(s, zaman, saat);
        else if (Degistir(id, delegate(Gorev x) { Yaz(s, x, saat); ZamanVer(x, zaman); SaatBul.GecmisiSustur(x, Tiktik.Simdi()); })) { g = gorevler.First(x => x.id == id); Ciz(); }
        if (g == null) { rutin = onceki; Ciz(); return false; } // yazdığı yerinde kalsın
        if (!Gorunur(g, cizilenGun)) Bildir((id == null ? Dil.T("Eklendi: ", "Added: ") : Dil.T("Kaydedildi: ", "Saved: ")) + ZamanAdi(zaman));
        return true;
    }

    // ---------- odak penceresi ----------

    internal OdakKaydi OdakKaydi { get; private set; }
    OdakPenceresi odakPenceresi;
    internal Tiktik Maskot { get { return tiktik; } }

    void OdakAc()
    {
        if (odakPenceresi == null) odakPenceresi = new OdakPenceresi(this, delegate { odakPenceresi = null; BellegiBirak(); });
        odakPenceresi.Goster();
    }

    internal void OdakDegisti() { if (odakPenceresi != null) odakPenceresi.Guncelle(); }

    /// Tiki koyar ya da kaldırır; bahçe, sevinme, sulama ve panelin küçülmesi buradan yürür.
    void Tikle(string id, DateTime gun, bool b)
    {
        string a = Anahtar(gun);
        Degistir(id, delegate(Gorev x) { x.bitenler.Remove(a); if (b) x.bitenler.Add(a); });
        int once = BugunAsama(gun);
        if (sulananGun != gun) { sulananGun = gun; sulanan = once; }
        Say(!b);
        int sonra = BugunAsama(gun);
        if (b && tiktik != null) tiktik.Kutla(Kalan() == 0, gun, sonra > sulanan ? sulanan : sonra, sonra); // tiki geri alıp yeniden atınca ikinci kez sulamaz
        if (b) sulanan = Math.Max(sulanan, sonra);
        if (b && Kalan() == 0) BitinceKucul();
    }

    UIElement Satir(Gorev g, DateTime gun)
    {
        string id = g.id;
        var metin = Yazi(g.metin, 13.5, "Yazi", new Thickness(0, 0, 22, 0));
        var ic = new StackPanel();
        string saat = SaatBul.Gunun(g, gun);
        var saatYazi = Yazi("", 12, "Soluk", new Thickness(8, 1, 5, 0));
        var ust = new DockPanel(); DockPanel.SetDock(saatYazi, Dock.Right);
        if (saat != null) { metin.Margin = new Thickness(0); ust.Children.Add(saatYazi); }
        ust.Children.Add(metin);
        ic.Children.Add(ust);
        string alt = string.Join(" · ", new[] { g.not, NeZamandan(g, gun), saat == null ? g.saat : null }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (alt != "") ic.Children.Add(Yazi(alt, 11.5, "Soluk", new Thickness(0, 1, 22, 0)));

        var kutu = new CheckBox { IsChecked = Bitti(g, gun), Content = ic };
        kutu.SetResourceReference(FrameworkElement.StyleProperty, "Is");
        AutomationProperties.SetName(kutu, g.metin);
        if (saat != null) AutomationProperties.SetHelpText(kutu, saat);

        Action boya = delegate
        {
            bool b = kutu.IsChecked == true;
            metin.TextDecorations = b ? TextDecorations.Strikethrough : null;
            metin.SetResourceReference(TextBlock.ForegroundProperty, b ? "Biten" : "Yazi");
            bool gecti = !b && SaatBul.Gecti(g, Tiktik.Simdi());
            saatYazi.Text = saat == null ? "" : gecti ? Dil.Gecti(saat) : saat;
            saatYazi.FontWeight = gecti ? FontWeights.SemiBold : FontWeights.Normal;
            saatYazi.SetResourceReference(TextBlock.ForegroundProperty, gecti ? "Vurgu" : b ? "Biten" : "Soluk");
        };
        boya();
        if (saat != null) saatYazilari.Add(boya);

        RoutedEventHandler tik = delegate { boya(); Tikle(id, gun, kutu.IsChecked == true); };
        kutu.Checked += tik; kutu.Unchecked += tik;

        var nokta = new Button { Content = "•••", FontSize = 8, Padding = new Thickness(5, 4, 5, 4), Margin = new Thickness(0, 5, 5, 0),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Opacity = 0 };
        nokta.SetResourceReference(FrameworkElement.StyleProperty, "SadeDugme");
        AutomationProperties.SetName(nokta, Dil.T("Seçenekler: ", "Options: ") + g.metin);

        var satir = new Grid();
        satir.Children.Add(kutu);
        satir.Children.Add(nokta);
        Action<bool> noktali = delegate(bool b) { nokta.Opacity = b ? 1 : 0; saatYazi.Opacity = b ? 0 : 1; }; // düğme saatin yerinde çıkar
        satir.MouseEnter += delegate { noktali(true); };
        satir.MouseLeave += delegate { noktali(nokta.IsKeyboardFocused); };
        nokta.GotKeyboardFocus += delegate { noktali(true); };
        nokta.LostKeyboardFocus += delegate { noktali(false); };
        nokta.Click += delegate { Ac(IsMenusu(id, satir), nokta); };
        satir.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Ac(IsMenusu(id, satir), null); };
        return satir;
    }

    // ---------- menüler ----------

    internal static void Ac(ContextMenu m, UIElement hedef)
    {
        if (hedef != null) { m.PlacementTarget = hedef; m.Placement = PlacementMode.Top; }
        else m.Placement = PlacementMode.MousePoint;
        m.HasDropShadow = false;
        m.IsOpen = true;
    }

    internal static MenuItem Oge(string ad, Action is_, bool secili = false)
    {
        var o = new MenuItem { Header = ad, IsChecked = secili };
        o.Click += delegate { is_(); };
        return o;
    }

    ContextMenu IsMenusu(string id, Grid satir)
    {
        var m = new ContextMenu();
        var g = gorevler.FirstOrDefault(x => x.id == id);
        if (g == null) return m;
        m.Items.Add(Oge(Dil.T("Düzenle", "Edit"), delegate { Duzenle(id, satir); }));
        if (!Bitti(g, cizilenGun)) m.Items.Add(Oge(g.saat == null ? Dil.T("Saat ver…", "Set a time…") : Dil.T("Saati değiştir…", "Change the time…"), delegate { Sonra(delegate { SaatVer(id, satir); }); }));
        if (g.tekrar != "yok") m.Items.Add(Oge(Dil.T("Günlerini değiştir…", "Change the days…"), delegate { RutinAc(id, null); }));
        else if (!Bitti(g, cizilenGun)) m.Items.Add(Oge(Dil.T("Rutin yap…", "Make it a routine…"), delegate { RutinAc(id, null); }));
        if (g.tekrar == "yok" && !Bitti(g, cizilenGun))
            m.Items.Add(Oge(Dil.T("Yarına bırak", "Move to tomorrow"), delegate
            {
                Degistir(id, delegate(Gorev x) { x.tarih = Anahtar(Bugun().AddDays(1)); });
                Ciz();
            }));
        m.Items.Add(Oge(Dil.T("Sil", "Delete"), delegate { Sil(id); }));
        return m;
    }

    /// Seçici işin altında açılır, kapanınca bir kez kaydeder.
    void SaatVer(string id, Grid satir)
    {
        var g = gorevler.FirstOrDefault(x => x.id == id);
        if (g == null) return;
        string saat = g.saat;
        SaatSecici.Ac(satir, saat, delegate(string s) { saat = s; }, delegate
        {
            if (saat == g.saat) return;
            Degistir(id, delegate(Gorev x) { x.saat = saat; x.haber = null; SaatBul.GecmisiSustur(x, Tiktik.Simdi()); });
            Ciz();
        }, true);
    }

    void Duzenle(string id, Grid satir)
    {
        var g = gorevler.FirstOrDefault(x => x.id == id);
        if (g == null) return;
        var t = new TextBox { Text = Birlestir(g), MaxLength = 200, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(FrameworkElement.StyleProperty, "SadeKutu");
        AutomationProperties.SetName(t, Dil.T("Düzenle", "Edit"));
        satir.Children.Clear();
        bool tamam = false;
        SaatSatiri saat = null;
        Action bak = delegate { saat.Guncelle(Gorunur(g, Bugun())); };
        saat = new SaatSatiri(t, g.saat, bak) { Margin = new Thickness(0, 5, 0, 0) };
        t.TextChanged += delegate { bak(); };
        bak();
        var ic = new StackPanel { Margin = new Thickness(35, 6, 8, 6) };
        ic.Children.Add(t); ic.Children.Add(saat);
        satir.Children.Add(ic);
        Action<bool> bitir = delegate(bool kaydet)
        {
            if (tamam) return;
            tamam = true;
            if (kaydet && t.Text.Trim().Length > 0)
                Degistir(id, delegate(Gorev x) { Yaz(saat.Metin, x, saat.Saat); SaatBul.GecmisiSustur(x, Tiktik.Simdi()); });
            Ciz();
        };
        t.PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { e.Handled = true; bitir(true); }
            else if (e.Key == Key.Escape) { e.Handled = true; bitir(false); }
        };
        t.LostKeyboardFocus += delegate { bitir(true); };
        Sonra(delegate
        {
            t.Focus();
            t.CaretIndex = t.Text.Length;
        });
    }

    /// Yazıdan işin adını ve notunu alır. saat verilmezse yazıda aranır; "" saatsiz demektir, yazıya dokunulmaz.
    internal static void Yaz(string s, Gorev g, string saat = null)
    {
        string eski = g.saat;
        Ayir(s, g);
        if (saat == null) SaatBul.Ayir(g); else g.saat = saat == "" ? null : saat;
        if (g.saat != eski) g.haber = null;
    }

    // "Ödevi bitir #Matematik" -> iş: Ödevi bitir, altında: Matematik. # sonrası satır sonuna kadar not sayılır.
    // "#42" gibi numaralar işin parçasıdır; rakamla başlayan not araya boşlukla yazılır: "Yükle # 18:30".
    internal static void Ayir(string s, Gorev g)
    {
        s = s.Trim();
        int i = s.IndexOf(" #", StringComparison.Ordinal);
        while (i >= 0 && i + 2 < s.Length && char.IsDigit(s[i + 2])) i = s.IndexOf(" #", i + 2, StringComparison.Ordinal);
        g.metin = i > 0 ? s.Substring(0, i).Trim() : s;
        g.not = i > 0 ? s.Substring(i + 2).Trim() : null;
        if (g.not == "") g.not = null;
    }

    /// Düzenlenecek yazı: ad ve not. Saat kutunun altındaki düğmede durur.
    internal static string Birlestir(Gorev g) { return string.IsNullOrWhiteSpace(g.not) ? g.metin : g.metin + (char.IsDigit(g.not[0]) ? " # " : " #") + g.not; }

    internal static string ZamanAdi(string z)
    {
        if (z[0] == 't') return Dil.TamGun(TarihOku(z));
        if (z == "bugun") return Dil.T("Bugün", "Today");
        if (z == "yarin") return Dil.T("Yarın", "Tomorrow");
        if (z == "hergun") return Dil.T("Her gün", "Every day");
        if (z.Length > 2) return string.Join(", ", z.Skip(1).Select(c => Dil.Kisa(c - '0')));
        return Dil.Her((DayOfWeek)((z[1] - '0') % 7));
    }

    static DateTime TarihOku(string z) { return DateTime.ParseExact(z.Substring(1), "yyyy-MM-dd", CultureInfo.InvariantCulture); }

    /// "Yarına eklendi: ", "Added for tomorrow: "
    internal static string EklendiYazisi(string z)
    {
        string[] gunler = { "pazara", "pazartesiye", "salıya", "çarşambaya", "perşembeye", "cumaya", "cumartesiye" };
        if (z == "bugun") return Dil.T("Bugüne eklendi: ", "Added for today: ");
        if (z == "yarin") return Dil.T("Yarına eklendi: ", "Added for tomorrow: ");
        if (z == "hergun") return Dil.T("Her güne eklendi: ", "Added for every day: ");
        if (z[0] == 'h') { int g = int.Parse(z.Substring(1)) % 7; return Dil.T("Her " + gunler[g] + " eklendi: ", "Added for every " + (DayOfWeek)g + ": "); }
        var t = TarihOku(z).DayOfWeek; string ad = gunler[(int)t];
        return Dil.T(char.ToUpper(ad[0], Dil.Kultur) + ad.Substring(1) + " eklendi: ", "Added for " + t + ": ");
    }

    internal ContextMenu ZamanMenusu(string secili, Action<string> secildi)
    {
        var m = new ContextMenu();
        foreach (var z in new[] { "bugun", "yarin", "hergun", "", "h1", "h2", "h3", "h4", "h5", "h6", "h7" })
        {
            if (z == "") { m.Items.Add(new Separator()); continue; }
            string sec = z;
            m.Items.Add(Oge(ZamanAdi(z), delegate { secildi(sec); }, z == secili));
        }
        return m;
    }

    ContextMenu AyarMenusu()
    {
        var m = new ContextMenu();
        if (tiktik != null)
        {
            var asama = tiktik.Odak;
            m.Items.Add(Oge(Dil.T("Odak", "Focus"), OdakAc));
            if (asama == Tiktik.Asama.Mola) m.Items.Add(Oge(Dil.T("Molayı geç", "Skip the break"), tiktik.OdakBaslat));
            if (asama == Tiktik.Asama.Calisma || asama == Tiktik.Asama.Mola) m.Items.Add(Oge(Dil.T("Odağı bırak", "Stop focusing"), tiktik.OdakBirak));
            m.Items.Add(new Separator());
        }
        m.Items.Add(Oge(Dil.T("Haftalık takvim", "Weekly calendar"), TakvimAc));
        m.Items.Add(Oge(Dil.T("Haftam", "My week"), HaftamAc));
        if (KartVar && HaftaKarti.Hafta(Tiktik.Simdi()) != BuHafta) m.Items.Add(Oge(Dil.T("Geçen haftam", "Last week"), KartAc));
        m.Items.Add(Oge(Dil.T("Bahçe", "Garden"), BahceAc));
        m.Items.Add(Oge(Dil.T("Gardırop", "Wardrobe"), GardiropAc));
        m.Items.Add(Oge(Dil.T("Ayarlar", "Settings"), AyarlarAc));
        m.Items.Add(new Separator());
        m.Items.Add(Oge(Dil.T("Kapat", "Quit"), delegate { kapaniyor = true; Application.Current.Shutdown(); }));
        return m;
    }

    internal void AyarKaydet()
    {
        try { File.WriteAllText(ayarYolu, json.Serialize(ayar), new UTF8Encoding(false)); } catch { Bildir(Dil.T("Ayar kaydedilemedi", "Could not save the setting")); }
    }

    internal static string KisayolYolu()
    {
        string klasor = Environment.GetFolderPath(Environment.SpecialFolder.Startup), eski = Path.Combine(klasor, "Günlük.lnk"); // ilk sürümdeki ad
        return File.Exists(eski) ? eski : Path.Combine(klasor, "Tiktik.lnk");
    }

    internal static bool AcilistaBaslar { get { return File.Exists(KisayolYolu()); } }

    internal void AcilisAyarla(bool ac)
    {
        try
        {
            if (ac) KisayolYaz(KisayolYolu(), Process.GetCurrentProcess().MainModule.FileName);
            else File.Delete(KisayolYolu());
        }
        catch { Bildir(Dil.T("Başlangıç ayarı değişmedi", "Startup setting did not change")); }
    }

    static dynamic KisayolAc(string lnk)
    {
        dynamic kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return kabuk.CreateShortcut(lnk);
    }

    static void KisayolYaz(string lnk, string exe)
    {
        dynamic k = KisayolAc(lnk);
        k.TargetPath = exe;
        k.WorkingDirectory = Path.GetDirectoryName(exe);
        k.Save();
    }

    /// Program taşındıysa başlangıç kısayolu boşa düşer; yeni yerini gösterir. Ayar kapalıysa ya da gösterdiği dosya duruyorsa dokunmaz.
    internal static void AcilisOnar(string lnk, string exe)
    {
        try
        {
            if (File.Exists(lnk) && !File.Exists((string)KisayolAc(lnk).TargetPath)) KisayolYaz(lnk, exe);
        }
        catch { }
    }

    // ---------- Tiktik ----------

    DateTime giyilenGun;
    bool suBekliyor, calismaGunu;
    List<DateTime> yayinAnlari = new List<DateTime>();
    public bool SuBekliyor { get { return suBekliyor; } }
    public bool CalismaGunu { get { return calismaGunu; } }
    public bool Dolassin { get { return ayar.dolassin; } }
    public bool DansEtsin { get { return ayar.dans; } }
    public bool Hatirlatsin { get { return ayar.hatirlat; } }
    public bool HepUstte { get { return ayar.ustte; } }

    /// Bugünün yayın saatlerinden birine 45 dakika ya da daha az mı kaldı?
    public bool YayinYakin
    {
        get { DateTime n = Tiktik.Simdi(); return yayinAnlari.Any(y => y > n && y - n <= TimeSpan.FromMinutes(45)); }
    }

    /// Tiktik'in o günkü hâli için listeye bakar.
    void GunuOku(DateTime gun)
    {
        var b = gorevler.Where(g => Gorunur(g, gun) && !Bitti(g, gun)).ToList();
        suBekliyor = b.Any(g => Dil.SuIsi(g.metin));
        calismaGunu = b.Any(g => Dil.CalismaIsi(g.metin));
        yayinAnlari = new List<DateTime>();
        foreach (var y in Yayinlar().Where(y => y.saat != null))
            foreach (var x in y.saat.Split(','))
            {
                TimeSpan t;
                if (!TimeSpan.TryParse(x.Trim(), out t)) continue;
                foreach (var g in new[] { gun, gun.AddDays(1) }) // yarın 00:30'daki yayın bu gece 23:45'ten itibaren yakındır
                    if (y.gunler.Contains(HaftaGunu(g))) yayinAnlari.Add(g + t);
            }
    }

    /// Açık panelin ekrandaki yeri; kapalıysa boş.
    public Rect PanelYeri
    {
        get
        {
            if (!acik || panel == null || panel.ActualHeight < 1) return Rect.Empty;
            return new Rect(pencere.Left + pencere.Width - 16 - panel.ActualWidth, pencere.Top + pencere.Height - 16 - panel.ActualHeight, panel.ActualWidth, panel.ActualHeight);
        }
    }

    public void PanelDegistir() { AcKapa(!acik, true); }
    public void MenuAc() { Ac(AyarMenusu(), null); }

    void PanelMerkezi()
    {
        double x = panel.ActualWidth - 30, y = panel.ActualHeight - 26;
        if (tiktik != null)
        {
            Point p = tiktik.Yeri;
            x = Math.Max(0, Math.Min(panel.ActualWidth, p.X - (pencere.Left + pencere.Width - 16 - panel.ActualWidth)));
            y = Math.Max(0, Math.Min(panel.ActualHeight, p.Y - (pencere.Top + pencere.Height - 16 - panel.ActualHeight)));
        }
        panelOlcek.CenterX = x;
        panelOlcek.CenterY = y;
    }

    static DoubleAnimation Gecis(double hedef, int ms, bool canli)
    {
        if (!canli || !SystemParameters.ClientAreaAnimation) ms = 0; // Windows'ta animasyon kapalıysa uy
        return new DoubleAnimation(hedef, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
    }

    void AcKapa(bool ac, bool canli)
    {
        if (acik == ac && canli) return;
        acik = ac;
        if (!ac) { Keyboard.ClearFocus(); }
        panel.Visibility = Visibility.Visible;
        panel.IsHitTestVisible = ac;
        PanelMerkezi();

        var olcek = Gecis(ac ? 1 : 0.1, ac ? 260 : 220, canli);
        panelOlcek.BeginAnimation(ScaleTransform.ScaleXProperty, olcek);
        panelOlcek.BeginAnimation(ScaleTransform.ScaleYProperty, olcek);
        var gorunme = Gecis(ac ? 1 : 0, ac ? 160 : 220, canli);
        gorunme.Completed += delegate { if (!acik) panel.Visibility = Visibility.Collapsed; };
        panel.BeginAnimation(UIElement.OpacityProperty, gorunme);
        if (tiktik != null) tiktik.PanelDegisti();
    }

    /// Son iş de bitince çizginin görünmesi için biraz bekler, sonra küçülür.
    void BitinceKucul()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1400) };
        t.Tick += delegate
        {
            t.Stop();
            if (Kalan() == 0 && !yeni.IsKeyboardFocused && yeni.Text.Length == 0 && rutin == null) AcKapa(false, true);
        };
        t.Start();
    }

    internal static bool TamEkranVar()
    {
        if (Tiktik.DenemeGorunur) return Tiktik.DenemeTamEkran;
        int d;
        return SHQueryUserNotificationState(out d) == 0 && (d == 2 || d == 3 || d == 4);
    }

    /// Açılıştan ve takvim kapandıktan sonra kullanılmayan belleği geri verir.
    void BellegiBirak()
    {
        var t = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(5) };
        t.Tick += delegate
        {
            t.Stop();
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1));
        };
        t.Start();
    }

    // ---------- yeni iş ----------

    void YeniGuncelle()
    {
        ipucu.Visibility = yeni.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        yeniSaat.Guncelle(secim == "bugun");
        bool gun = secim[0] == 't';
        zBugun.Tag = secim == "bugun" ? "secili" : null; zYarin.Tag = secim == "yarin" ? "secili" : null; zGun.Tag = gun ? "secili" : null;
        zGun.Content = gun ? TarihOku(secim).ToString(Dil.T("d MMM ddd", "ddd, MMM d"), Dil.Kultur) : Dil.T("Başka gün", "Later");
        yeniSaat.Visibility = zamanlar.Visibility = yeni.IsKeyboardFocused || yeni.Text.Length > 0 || zamanlar.IsKeyboardFocusWithin || gunMenusuAcik || SaatSecici.Acik
            ? Visibility.Visible : Visibility.Collapsed;
    }

    Button zBugun, zYarin, zGun;
    SaatSatiri yeniSaat;
    bool gunMenusuAcik;

    /// Yazarken kutunun altında duran seçenekler.
    void ZamanlariKur()
    {
        zamanlar.Children.Clear();
        yeniSaat = new SaatSatiri(yeni, null, YeniGuncelle) { Margin = new Thickness(0, -4, 0, 10) };
        ((ContentControl)pencere.FindName("SaatYeri")).Content = yeniSaat;
        Action<string> sec = delegate(string z) { secim = z; YeniGuncelle(); Sonra(delegate { yeni.Focus(); }); };
        Func<string, Action, Button> cip = delegate(string ad, Action is_)
        {
            var d = new Button { Content = ad, Margin = new Thickness(0, 0, 5, 6), Padding = new Thickness(9, 4, 9, 5) };
            d.SetResourceReference(FrameworkElement.StyleProperty, "Cip");
            d.Click += delegate { is_(); };
            zamanlar.Children.Add(d);
            return d;
        };
        zBugun = cip(ZamanAdi("bugun"), delegate { sec("bugun"); });
        zYarin = cip(ZamanAdi("yarin"), delegate { sec("yarin"); });
        zGun = cip("", delegate
        {
            var m = new ContextMenu();
            for (int i = 2; i < 8; i++) { string z = "t" + Anahtar(Bugun().AddDays(i)); m.Items.Add(Oge(ZamanAdi(z), delegate { sec(z); }, z == secim)); }
            gunMenusuAcik = true;
            m.Closed += delegate { gunMenusuAcik = false; Sonra(YeniGuncelle); };
            Ac(m, zGun);
        });
        cip(Dil.T("Rutin", "Routine"), delegate { string s = yeniSaat.Metin, sa = yeniSaat.Saat; secim = "bugun"; yeniSaat.Sifirla(); yeni.Clear(); RutinAc(null, s, sa); });
    }

    void Ekle()
    {
        if (yeni.Text.Trim().Length == 0) return;
        var g = YeniIs(yeniSaat.Metin, secim, yeniSaat.Saat);
        if (g == null) return; // kaydedilemedi, yazdığı yerinde kalsın
        string zaman = secim;
        secim = "bugun";
        yeniSaat.Sifirla();
        yeni.Clear();
        if (!Gorunur(g, cizilenGun)) Bildir(Dil.T("Eklendi: ", "Added: ") + ZamanAdi(zaman));
    }

    /// "bugun", "yarin", "t2027-01-08", "hergun" ya da haftanın günleriyle "h135".
    static void ZamanVer(Gorev g, string zaman)
    {
        g.tekrar = zaman == "hergun" ? "hergun" : zaman[0] == 'h' ? "haftalik" : "yok";
        g.gunler = g.tekrar == "haftalik" ? zaman.Skip(1).Select(c => c - '0').ToArray() : null;
        if (g.tekrar == "yok") g.tarih = zaman[0] == 't' ? zaman.Substring(1) : Anahtar(Bugun().AddDays(zaman == "yarin" ? 1 : 0));
    }

    /// İşi listeye ekleyip kaydeder; kaydedilemezse null döner.
    internal Gorev YeniIs(string yazi, string zaman, string saat = null)
    {
        Yukle();
        var g = new Gorev { id = YeniId(), bitenler = new List<string>(), tekrar = "yok" };
        Yaz(yazi, g, saat);
        ZamanVer(g, zaman);
        SaatBul.GecmisiSustur(g, Tiktik.Simdi());
        gorevler.Add(g);
        if (!Kaydet()) { gorevler.Remove(g); return null; }
        Ciz();
        return g;
    }

    /// Yazı kutusunun yerinde kısa süreli mesaj.
    void Bildir(string s, int saniye = 3)
    {
        BildirimiKapat();
        ipucu.Text = s;
        bildirim.Interval = TimeSpan.FromSeconds(saniye);
        bildirim.Start();
    }

    void BildirimiKapat()
    {
        bildirim.Stop();
        ipucu.Text = YeniIsYazisi;
        geriAl.Visibility = Visibility.Collapsed;
    }

    // ---------- pencere ----------

    internal void RenkleriKur()
    {
        bool koyu = ayar.gorunum == "koyu";
        if (ayar.gorunum != "koyu" && ayar.gorunum != "acik")
        {
            object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
            koyu = v is int && (int)v == 0;
        }
        string[] ad = { "Zemin", "Ustunde", "Cizgi", "Kutu", "Yazi", "Soluk", "Biten", "Vurgu" };
        string[] renk = koyu
            ? new[] { "#262624", "#30302E", "#3D3D3A", "#6B6A63", "#ECEAE2", "#A3A199", "#85837B", "#D97757" }
            : new[] { "#FAF9F5", "#F0EEE6", "#E8E6DC", "#C4C1B5", "#30302E", "#73726C", "#9A988F", "#D97757" };
        for (int i = 0; i < ad.Length; i++)
        {
            var f = new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk[i]));
            f.Freeze();
            Application.Current.Resources[ad[i]] = f;
        }
    }

    void Yerlestir()
    {
        if (pencere == null) return;
        Rect a = SystemParameters.WorkArea;
        pencere.Height = Math.Min(660, a.Height);
        ((ScrollViewer)pencere.FindName("Kaydir")).MaxHeight = pencere.Height - 262; // üst başlık ile altta yazarken açılan seçenekler sığsın
        pencere.Left = a.Right - pencere.Width;
        pencere.Top = a.Bottom - pencere.Height;
    }

    void PencereyiHazirla()
    {
        hwnd = new WindowInteropHelper(pencere).Handle;
        MasaustuneBagla(pencere, delegate { return ayar.ustte; });
        KatmanKur();
    }

    public void KatmanKur()
    {
        KatmaniUygula(hwnd, ayar.ustte);
        if (tiktik != null) tiktik.KatmanYenile();
    }

    /// Pencereyi masaüstüne ait yapar: Alt+Tab'da çıkmaz, Win+D'de kalır, üstte değilse öbür pencerelerin altında durur.
    internal static void MasaustuneBagla(Window w, Func<bool> ustte)
    {
        IntPtr h = new WindowInteropHelper(w).Handle;
        HwndSource.FromHwnd(h).AddHook(delegate(IntPtr a, int msg, IntPtr wp, IntPtr l, ref bool islendi)
        {
            if (msg == 0x46 && !ustte()) // WM_WINDOWPOSCHANGING: tıklanınca öne çıkmasın
            {
                var p = (WINDOWPOS)Marshal.PtrToStructure(l, typeof(WINDOWPOS));
                if ((p.flags & 0x4) == 0 && p.sonra != new IntPtr(-2))
                {
                    p.sonra = new IntPtr(1);
                    Marshal.StructureToPtr(p, l, false);
                }
            }
            return IntPtr.Zero;
        });
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000080);
        IntPtr masaustu = FindWindow("Progman", null);
        if (masaustu != IntPtr.Zero)
        {
            if (IntPtr.Size == 8) SetWindowLongPtr(h, -8, masaustu); else SetWindowLong(h, -8, masaustu.ToInt32());
        }
        KatmaniUygula(h, ustte());
    }

    /// Tıklanınca öne geçmez, Alt+Tab'da çıkmaz.
    internal static void OdakAlma(Window w) { IntPtr h = new WindowInteropHelper(w).Handle; SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000080); }

    internal static void TiklamayiGecir(Window w)
    {
        IntPtr h = new WindowInteropHelper(w).Handle;
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20);
    }

    internal static void KatmaniUygula(IntPtr h, bool ustte)
    {
        // -1 hep üstte, -2 normal, 1 en altta
        if (ustte) SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x213); // 0x200: sahibi (masaüstü) yerinde kalsın, yoksa Windows isteği yok sayar
        else
        {
            SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x213);
            SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, 0x213);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WINDOWPOS { public IntPtr hwnd, sonra; public int x, y, cx, cy; public uint flags; }

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr sonra, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int durum);
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr h, IntPtr az, IntPtr cok);
    [DllImport("user32.dll")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string sinif, string ad);
}
