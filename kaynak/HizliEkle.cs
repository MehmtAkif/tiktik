// Kısayolla iş ekleme: hangi programda olursan ol ekranın ortasında küçük bir kutu açılır, Tiktik üstüne oturur.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

/// Yazının başındaki ya da sonundaki gün sözünü bulur: "yarın mantık çalış", "kitap oku her gün", "cuma ödevi yükle".
static class GunBul
{
    static readonly string[] Tr = { "pazartesi", "sali", "carsamba", "persembe", "cuma", "cumartesi", "pazar" };
    static readonly string[] En = { "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday" };
    static readonly List<KeyValuePair<string[], string>> Sozler = Kur();

    static List<KeyValuePair<string[], string>> Kur()
    {
        var d = new Dictionary<string, string> { { "bugun", "bugun" }, { "today", "bugun" }, { "yarin", "yarin" }, { "tomorrow", "yarin" },
            { "obur gun", "+2" }, { "day after tomorrow", "+2" }, { "her gun", "hergun" }, { "every day", "hergun" } };
        for (int i = 0; i < 7; i++)
        {
            string h = "h" + (i + 1), g = "g" + (i + 1);
            d["her " + Tr[i]] = d["her " + Tr[i] + " gunu"] = d["every " + En[i]] = h;
            d[Tr[i]] = d[Tr[i] + " gunu"] = d[En[i]] = d["on " + En[i]] = g;
        }
        return d.Select(k => new KeyValuePair<string[], string>(k.Key.Split(' '), k.Value)).OrderByDescending(k => k.Key.Length).ToList();
    }

    /// Harf büyüklüğüne ve Türkçe harflere takılmasın: "Yarın", "YARIN" ve "yarin" aynıdır.
    static string Sade(string s)
    {
        return new string(s.Replace('İ', 'i').ToLowerInvariant().Select(c => { int i = "ışçöüğ".IndexOf(c); return i < 0 ? c : "iscoug"[i]; }).ToArray()).Trim(',', '.', ':', ';');
    }

    /// Zamanı döner (bugun, yarin, hergun, h1..h7 ya da "t2027-01-08"); bulamazsa null. "kalan" gün sözü çıkmış yazıdır.
    internal static string Bul(string metin, DateTime bugun, out string kalan)
    {
        kalan = metin = metin.Trim();
        var k = metin.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var s = k.Select(x => Sade(x)).ToArray();
        foreach (bool bas in new[] { true, false })
            foreach (var z in Sozler)
            {
                int n = z.Key.Length, yer = bas ? 0 : k.Length - n;
                if (k.Length <= n || !z.Key.SequenceEqual(s.Skip(yer).Take(n))) continue;
                string komsu = bas ? s[n] : s[yer - 1];
                if (new[] { "ve", "and", "veya", "or", "ya", "ile", "-" }.Contains(komsu)) return null; // "cumartesi ve pazar": tek güne indirilmez
                bool parcasi = bas && new[] { "namaz", "alisveris", "kahvalti" }.Any(x => komsu.StartsWith(x)); // "cuma namazı" işin adıdır
                if (!parcasi)
                {
                    kalan = string.Join(" ", bas ? k.Skip(n) : k.Take(yer));
                    if (bas && char.IsUpper(metin[0])) kalan = Dil.Kultur.TextInfo.ToUpper(kalan[0]) + kalan.Substring(1);
                }
                if (z.Value[0] == '+') return "t" + Widget.Anahtar(bugun.AddDays(2));
                if (z.Value[0] != 'g') return z.Value;
                int fark = (int.Parse(z.Value.Substring(1)) - Widget.HaftaGunu(bugun) + 7) % 7;
                return "t" + Widget.Anahtar(bugun.AddDays(fark == 0 ? 7 : fark)); // cuma günü "cuma" yazılırsa gelecek cuma
            }
        return null;
    }
}

/// Her programda geçerli kısayol. Tam ekranda bırakılır ki oyun kendi tuşunu kullanabilsin.
class Kisayol
{
    readonly Action basildi;
    readonly HwndSource kaynak;
    readonly DispatcherTimer bak = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
    string istenen = "";
    bool kayitli;

    internal bool Dolu { get; private set; } // başka bir program kullanıyor

    public Kisayol(Action basildi)
    {
        this.basildi = basildi;
        kaynak = new HwndSource(new HwndSourceParameters("TiktikKisayol") { ParentWindow = new IntPtr(-3), WindowStyle = 0 }); // yalnız mesaj alan pencere
        kaynak.AddHook(Mesaj);
        bak.Tick += delegate { Bak(); };
    }

    public void Kur(string secim)
    {
        Birak();
        istenen = secim; Dolu = false;
        bak.IsEnabled = secim == "bosluk" || secim == "t";
        if (bak.IsEnabled) Bak();
    }

    /// 3 saniyede bir: tam ekrana girilince bırakır, çıkılınca geri alır.
    void Bak()
    {
        bool tam = Widget.TamEkranVar();
        if (tam) { Birak(); return; }
        if (kayitli) return;
        kayitli = istenen == "t" ? RegisterHotKey(kaynak.Handle, 1, 0x4005, 0x54) : RegisterHotKey(kaynak.Handle, 1, 0x4006, 0x20); // Alt+Shift+T, Ctrl+Shift+Boşluk; basılı tutunca tekrarlamaz
        Dolu = !kayitli;
    }

    void Birak() { if (kayitli) UnregisterHotKey(kaynak.Handle, 1); kayitli = false; }

    IntPtr Mesaj(IntPtr h, int m, IntPtr w, IntPtr l, ref bool tamam)
    {
        if (m == 0x312) { tamam = true; if (!Widget.TamEkranVar()) basildi(); }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint tuslar, uint tus);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
}

public class HizliEkle
{
    const double Ust = 62, Kenar = 16, En = 430; // kutunun üstünde Tiktik'e, çevresinde gölgeye kalan yer
    static string taslak = "";          // başka yere tıklanınca yazılan kaybolmasın

    readonly Widget widget;
    readonly Window pencere;
    readonly TextBox yazi;
    readonly TextBlock ipucu, sonuc;
    readonly StackPanel tamamSatiri;
    readonly Button gun, saat;
    readonly Border cip;
    readonly Action<double, double, bool> poz;
    readonly TranslateTransform ziplama = new TranslateTransform();
    readonly DispatcherTimer kapat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.3) };
    IntPtr onceki;
    string elle, zaman = "bugun", kalan = "", bulunanSaat, kaldirilanSaat, secilenSaat, gecerliSaat;
    bool kapandi;

    internal bool Eklendi { get; private set; }

    public HizliEkle(Widget w, Tiktik t, Action kapaninca)
    {
        widget = w;
        yazi = new TextBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 8, 1), MaxLength = 300 };
        yazi.SetResourceReference(FrameworkElement.StyleProperty, "SadeKutu");
        yazi.FontSize = 14.5;
        AutomationProperties.SetName(yazi, Dil.T("Yeni iş", "New task"));
        ipucu = Widget.Yazi(Dil.T("Yeni iş ekle", "Add a task"), 14.5, "Soluk", new Thickness(21, 0, 8, 1));
        ipucu.VerticalAlignment = VerticalAlignment.Center; ipucu.IsHitTestVisible = false;

        gun = new Button { Padding = new Thickness(11, 4, 11, 5) };
        gun.SetResourceReference(FrameworkElement.StyleProperty, "SadeDugme");
        gun.Click += delegate { Widget.Ac(widget.ZamanMenusu(zaman, delegate(string z) { elle = z; Guncelle(); yazi.Focus(); }), gun); };
        cip = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center, Child = gun };

        saat = new Button { Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, Focusable = false };
        saat.SetResourceReference(FrameworkElement.StyleProperty, "Cip");
        saat.Click += delegate { SaatSecici.Ac(saat, gecerliSaat, SaatSec, delegate { }); };

        var tik = new Path { Data = Geometry.Parse("M0,6 L5,11 L14,0"), StrokeThickness = 2.4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 11, 0) };
        tik.SetResourceReference(Shape.StrokeProperty, "Vurgu");
        sonuc = Widget.Yazi("", 14.5, "Yazi", new Thickness(0)); sonuc.VerticalAlignment = VerticalAlignment.Center;
        sonuc.TextWrapping = TextWrapping.NoWrap; sonuc.TextTrimming = TextTrimming.CharacterEllipsis; sonuc.MaxWidth = En - 70;
        tamamSatiri = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(19, 0, 0, 1), Visibility = Visibility.Collapsed };
        tamamSatiri.Children.Add(tik); tamamSatiri.Children.Add(sonuc);

        var satir = new DockPanel();
        DockPanel.SetDock(cip, Dock.Right);
        satir.Children.Add(cip);
        DockPanel.SetDock(saat, Dock.Right); satir.Children.Add(saat);
        var yaziYeri = new Grid(); yaziYeri.Children.Add(ipucu); yaziYeri.Children.Add(yazi);
        satir.Children.Add(yaziYeri);
        var ic = new Grid(); ic.Children.Add(satir); ic.Children.Add(tamamSatiri);

        var golge = Cerceve(null); golge.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.35 };
        var kok = new Grid { RenderTransform = new TranslateTransform() };
        kok.Children.Add(golge); kok.Children.Add(Cerceve(ic));
        var tiktik = t.Kukla(out poz);
        RenderOptions.SetEdgeMode(tiktik, EdgeMode.Aliased);
        tiktik.HorizontalAlignment = HorizontalAlignment.Left; tiktik.VerticalAlignment = VerticalAlignment.Top; tiktik.IsHitTestVisible = false;
        tiktik.Margin = new Thickness(Kenar + 46, Ust - 24, 0, 0);
        tiktik.RenderTransform = new TransformGroup { Children = { new ScaleTransform(3, 3), ziplama } };
        kok.Children.Add(tiktik);

        pencere = new Window { Title = "Tiktik", Width = En + 2 * Kenar, Height = Ust + 50 + Kenar + 6, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            AllowsTransparency = true, Background = Brushes.Transparent, Topmost = true, WindowStartupLocation = WindowStartupLocation.Manual, Content = kok, FontFamily = new FontFamily("Segoe UI"),
            UseLayoutRounding = true, SnapsToDevicePixels = true };
        TextOptions.SetTextFormattingMode(pencere, TextFormattingMode.Display);
        pencere.PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && SaatSecici.Kapat()) e.Handled = true;
            else if (e.Key == Key.Escape) { e.Handled = true; taslak = ""; Kapat(true); }
            else if (e.Key == Key.Enter && yazi.IsKeyboardFocused) { e.Handled = true; Ekle(); }
        };
        pencere.Deactivated += delegate { if (!Eklendi && !kapandi) { taslak = yazi.Text; Kapat(false); } };
        pencere.Closed += delegate { kapandi = true; kapat.Stop(); kapaninca(); };
        kapat.Tick += delegate { Kapat(false); };
        yazi.TextChanged += delegate { if (yazi.Text.Trim() == "") elle = secilenSaat = null; Guncelle(); };
        yazi.SelectionChanged += delegate { Bak(); };
    }

    static Border Cerceve(UIElement ic)
    {
        var b = new Border { Width = En, Height = 50, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Child = ic,
            Margin = new Thickness(Kenar, Ust, Kenar, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        b.SetResourceReference(Border.BackgroundProperty, "Zemin"); b.SetResourceReference(Border.BorderBrushProperty, "Cizgi");
        return b;
    }

    public void Goster()
    {
        onceki = GetForegroundWindow();
        var m = new EKRAN { boy = 40 };
        double o = SystemParameters.PrimaryScreenWidth > 0 ? GetSystemMetrics(0) / SystemParameters.PrimaryScreenWidth : 1;
        Rect a = GetMonitorInfo(MonitorFromWindow(onceki, 1), ref m) ? new Rect(m.l2 / o, m.t2 / o, (m.r2 - m.l2) / o, (m.b2 - m.t2) / o) : SystemParameters.WorkArea;
        pencere.Left = Math.Round(a.Left + (a.Width - pencere.Width) / 2);
        pencere.Top = Math.Round(a.Top + a.Height * 0.42 - Ust - 25);
        yazi.Text = taslak; yazi.CaretIndex = taslak.Length; taslak = "";
        Guncelle();
        pencere.Show(); pencere.Activate(); yazi.Focus();

        var sure = TimeSpan.FromMilliseconds(170);
        var kok = (Grid)pencere.Content;
        kok.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, sure));
        ziplama.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-26, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = new BounceEase { Bounces = 1, Bounciness = 4 } });
    }

    /// Gün sözünü arar, düğmeye yazar. Düğmeden gün seçildiyse yazıdaki söze dokunmaz.
    void Guncelle()
    {
        var g = new Gorev();
        Widget.Ayir(yazi.Text, g);
        bulunanSaat = SaatBul.Ayir(g);
        bool kalsin = secilenSaat == null;                          // kaldırılan saat yazıda kalır
        if (bulunanSaat != null && bulunanSaat == kaldirilanSaat && kalsin) Widget.Ayir(yazi.Text, g);
        string z = elle ?? GunBul.Bul(g.metin, Widget.Bugun(), out kalan);
        if (elle != null) kalan = g.metin;
        g.metin = kalan;
        if (bulunanSaat == null && (bulunanSaat = SaatBul.Ayir(g)) != null && bulunanSaat == kaldirilanSaat && kalsin) g.metin = kalan; // "yarın 18.30 dişçi": gün çıkınca saat başta kalır
        if (bulunanSaat == null) kaldirilanSaat = null;
        kalan = Widget.Birlestir(g);
        zaman = z ?? "bugun";
        string s = gecerliSaat = bulunanSaat != null && bulunanSaat != kaldirilanSaat ? bulunanSaat : secilenSaat;
        bool gecti = s != null && zaman == "bugun" && string.CompareOrdinal(s, Tiktik.Simdi().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)) <= 0;
        saat.Content = s == null ? Dil.T("Saat ekle", "Add a time") : gecti ? Dil.Gecti(s) : s;
        saat.Tag = s == null || gecti ? null : "secili";
        Widget.IpucuVer(saat, s == null ? Dil.T("Saat ekle", "Add a time") : Dil.T("Saati değiştir: ", "Change the time: ") + s);
        ipucu.Visibility = yazi.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        gun.Content = Widget.ZamanAdi(zaman);
        AutomationProperties.SetName(gun, Dil.T("Ne zaman: ", "When: ") + gun.Content);
        cip.SetResourceReference(Border.BackgroundProperty, z != null ? "Vurgu" : "Ustunde");
        if (z != null) gun.Foreground = Brushes.White; else gun.ClearValue(Control.ForegroundProperty);
        Bak();
    }

    /// Seçilen saat, yazılmış olanın yerine geçer. null: saat kaldırıldı, yazı olduğu gibi kalır.
    void SaatSec(string s)
    {
        string k;
        bool yazili = bulunanSaat != null && bulunanSaat != kaldirilanSaat;
        secilenSaat = s;
        if (s == null || yazili && SaatBul.Bul(yazi.Text, out k) == null) kaldirilanSaat = bulunanSaat;
        else if (yazili) { SaatBul.Bul(yazi.Text, out k); yazi.Text = k; yazi.CaretIndex = k.Length; }
        Guncelle();
    }

    /// Gözleri yazıyı izler.
    void Bak()
    {
        if (Eklendi) return;
        int n = yazi.CaretIndex;
        poz(n < 7 ? -1 : n < 14 ? 0 : 1, 1, false);
    }

    void Ekle()
    {
        if (Eklendi || kalan.Trim().Length == 0) return;
        var g = widget.YeniIs(kalan, zaman, gecerliSaat ?? "");
        Eklendi = g != null;
        if (!Eklendi) { gun.Content = Dil.T("Kaydedilemedi", "Could not save"); return; } // yazdığı yerinde kalır, yeniden deneyebilir
        sonuc.Text = Widget.EklendiYazisi(zaman) + g.metin + (g.saat == null ? "" : ", " + g.saat);
        ((UIElement)yazi.Parent).Visibility = cip.Visibility = saat.Visibility = Visibility.Collapsed;
        tamamSatiri.Visibility = Visibility.Visible;
        poz(0, 0, true);
        ziplama.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -9, TimeSpan.FromMilliseconds(130)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(3), EasingFunction = new QuadraticEase() });
        kapat.Start();
        OnaDon();
    }

    void OnaDon() { if (pencere.IsActive && onceki != IntPtr.Zero) SetForegroundWindow(onceki); }

    /// Esc ile kapanınca önceki pencereye döner; başka yere tıklandıysa orada kalır.
    internal void Kapat(bool don)
    {
        if (kapandi) return;
        kapandi = true;
        if (don) OnaDon();
        pencere.Close();
    }

    [StructLayout(LayoutKind.Sequential)] struct EKRAN { public int boy, l, t, r, b, l2, t2, r2, b2, bayrak; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref EKRAN m);
}
