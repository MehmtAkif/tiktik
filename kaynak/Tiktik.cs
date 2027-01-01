// Tiktik: masaüstünde gezen maskot. Kendi küçük penceresi vardır; yürürken yalnız pencere taşınır,
// çizim ancak poz değişince yenilenir. Üstü kapalıyken, tam ekran uygulamada ve dururken neredeyse hiç çalışmaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

public enum Hal { Dur, Yuru, Kurcala, Kartopu, Otur, Su, Kitap, Esne, Uyu, Uyan, ElSalla, Kutla, Balon, Havada, Tutulu, Sersem, Dans, Sevil, Odak, Cay, Top, Sula, Zarf, Hatirlat, Kostum }

public partial class Tiktik
{
    const double B = 3;                 // bir pikselin ekrandaki boyu
    const int W = 170, H = 150;         // pencere
    const double AyakX = 85, AyakY = 132; // ayakların pencere içindeki yeri
    const double Tutma = 48;            // tutunduğu nokta ayaklardan bu kadar yukarıda
    const double Yercekimi = 2000;

    struct Yer { public double X1, X2, Y; public int Tur; } // 0 yer, 1 panel, 2 simge

    readonly Widget widget;
    readonly Window pencere;
    readonly Canvas govde = new Canvas { Width = 16, Height = 10 }, kiyafet = new Canvas(), esya = new Canvas(), isik = new Canvas();
    readonly Rectangle solKol, sagKol, solGoz, sagGoz;
    readonly Rectangle[] bacak = new Rectangle[4], parca;
    static readonly double[] BacakX = { 3, 5, 10, 12 };
    readonly Border balonYazi; readonly TextBlock yazi;
    readonly DispatcherTimer kalp;
    readonly Stopwatch saat = Stopwatch.StartNew();
    readonly Random zar = new Random();
    IntPtr hwnd;
    double olcek = 1;                   // ekran ölçeği (DPI)
    bool bitti, basili;

    Hal hal = Hal.Dur;
    double x, y, vx, vy, aci, acisal, sure, gecen, sonAn, sonKirpma, yaziBitis;
    int yon = -1, kare = -1;
    Rect alan;                          // üzerinde yaşadığı ekranın çalışma alanı
    Yer ustunde; bool yerde;
    double hedefX; bool kenardanIn;
    double balonHedefY; bool balonVar;
    List<Rect> simgeler = new List<Rect>(); double simgeAn = -99;
    double kapaliAn = -1, bakisAn = -9; bool kapali;
    Hal sonraki = Hal.Dur; bool sonrakiVar;

    // tutma ve fırlatma
    Smg fareBas; double basAn; double sarkacVx;
    readonly Queue<double[]> iz = new Queue<double[]>();
    bool ustte;

    // günlük işler
    double oturmaBasi, sonEsneme = -9999, sonSu = -9999;
    string esyaAdi = "";
    Kiyafet giydigi;
    Kartopu kartopu;

    public Tiktik(Widget w)
    {
        widget = w;
        var p = parca = GovdeKur(govde, kiyafet, esya);
        for (int i = 0; i < 4; i++) bacak[i] = p[i];
        solGoz = p[4]; sagGoz = p[5]; solKol = p[6]; sagKol = p[7];

        yazi = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        yazi.SetResourceReference(TextBlock.ForegroundProperty, "Yazi");
        balonYazi = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 4, 9, 5), BorderThickness = new Thickness(1), Child = yazi,
            Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, MaxWidth = W - 4 };
        balonYazi.SetResourceReference(Border.BackgroundProperty, "Zemin");
        balonYazi.SetResourceReference(Border.BorderBrushProperty, "Cizgi");

        var tut = new Border { Width = 60, Height = 46, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Cursor = Cursors.Hand,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(AyakX - 30, AyakY - 38, 0, 0) };
        RenderOptions.SetEdgeMode(govde, EdgeMode.Aliased);
        govde.HorizontalAlignment = HorizontalAlignment.Left; govde.VerticalAlignment = VerticalAlignment.Top;
        govde.IsHitTestVisible = false;
        isik.IsHitTestVisible = false; RenderOptions.SetEdgeMode(isik, EdgeMode.Aliased);

        var kok = new Grid();
        RenderOptions.SetBitmapScalingMode(bitki, BitmapScalingMode.NearestNeighbor); RenderOptions.SetBitmapScalingMode(toprak, BitmapScalingMode.NearestNeighbor);
        bitkiKap.Children.Add(bitki);
        kok.Children.Add(tut); kok.Children.Add(toprak); kok.Children.Add(bitkiKap); kok.Children.Add(govde); kok.Children.Add(isik); kok.Children.Add(balonYazi);
        pencere = new Window { Title = "Tiktik", Width = W, Height = H, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            ShowActivated = false, AllowsTransparency = true, Background = Brushes.Transparent, WindowStartupLocation = WindowStartupLocation.Manual, Content = kok,
            FontFamily = new FontFamily("Segoe UI"), Left = -4000, Top = 0 };
        TextOptions.SetTextFormattingMode(pencere, TextFormattingMode.Display);
        pencere.SourceInitialized += delegate
        {
            hwnd = new WindowInteropHelper(pencere).Handle;
            olcek = PresentationSource.FromVisual(pencere).CompositionTarget.TransformToDevice.M11;
            Widget.MasaustuneBagla(pencere, delegate { return ustte || widget.HepUstte; });
        };

        tut.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { fareBas = Fare(); basAn = An(); basili = true; if (e.ClickCount >= 2) { cift = true; tekTik.Stop(); } tut.CaptureMouse(); Hizlan(0); };
        tut.MouseLeftButtonUp += delegate { bool b = basili; basili = false; tut.ReleaseMouseCapture(); if (hal == Hal.Tutulu) Firlat(); else if (b) Tiklandi(); cift = false; };
        tut.LostMouseCapture += delegate { if (basili) { basili = false; if (hal == Hal.Tutulu) Firlat(); } };
        tut.MouseRightButtonUp += delegate { widget.MenuAc(); };
        kalp = new DispatcherTimer(DispatcherPriority.Render);
        kalp.Tick += delegate { Tik(); };
        tekTik.Tick += delegate { tekTik.Stop(); panelAn = An(); widget.PanelDegistir(); };
        muzikBak.Tick += delegate { MuzikBak(); };
        yilbasi.Tick += delegate { YilbasiAdim(); };
        cekmeBak.Tick += delegate { CekmeBak(); };
        odakSaat.Tick += delegate { OdakAdim(); widget.OdakDegisti(); };
        zilNobet.Tick += delegate { ZilNobet(); };
    }

    /// Gövdeyi çizer; dönen sıra: dört bacak, sol göz, sağ göz, sol kol, sağ kol, sol kulak, sağ kulak, gövde. Renk Giydir'de verilir.
    static Rectangle[] GovdeKur(Canvas govde, Canvas kiyafet, Canvas esya)
    {
        var koyu = Firca("#262624");
        var p = new Rectangle[11];
        p[8] = Kutu(null, 2, -1, 2, 1); p[9] = Kutu(null, 12, -1, 2, 1); p[10] = Kutu(null, 2, 0, 12, 8);
        for (int i = 8; i < 11; i++) govde.Children.Add(p[i]);
        for (int i = 0; i < 4; i++) p[i] = Kutu(null, BacakX[i], 8, 1, 2);
        p[4] = Kutu(koyu, 4, 2, 1, 2); p[5] = Kutu(koyu, 11, 2, 1, 2);
        p[6] = Kutu(null, 0, 4, 2, 2); p[7] = Kutu(null, 14, 4, 2, 2);
        for (int i = 0; i < 6; i++) govde.Children.Add(p[i]);
        govde.Children.Add(kiyafet);
        govde.Children.Add(esya);
        govde.Children.Add(p[6]); govde.Children.Add(p[7]);
        return p;
    }

    /// Rengi, kulakları ve o günün kıyafetini verir. Kulaklar kıyafetin arkasındadır; geniş kenarlı şapkada uzayıp üstünden görünür.
    static void Giydir(Rectangle[] p, Canvas kiyafet, Ayar ayar, Kiyafet k)
    {
        var renk = Firca(Karakter.Renk(ayar));
        foreach (int i in new[] { 0, 1, 2, 3, 6, 7, 8, 9, 10 }) p[i].Fill = renk;
        int boy = Karakter.Kulakli(ayar) ? k.KulakBoyu : 0;
        for (int i = 8; i < 10; i++)
        {
            p[i].Visibility = boy > 0 ? Visibility.Visible : Visibility.Hidden;
            p[i].Height = boy; Canvas.SetTop(p[i], -boy);
        }
        k.Giydir(kiyafet, Karakter.Kulakli(ayar));
    }

    /// Tanıtım için hareketsiz resim.
    internal static Canvas Resim(Ayar ayar, Kiyafet kiyafet, string esyaAdi, double solKolY, double sagKolY)
    {
        Canvas c = new Canvas(), k = new Canvas(), e = new Canvas();
        var p = GovdeKur(c, k, e);
        Canvas.SetTop(p[6], solKolY); Canvas.SetTop(p[7], sagKolY);
        if (esyaAdi == "sevinc") p[4].Visibility = p[5].Visibility = Visibility.Hidden;
        EsyaCiz(e, esyaAdi);
        Giydir(p, k, ayar, kiyafet);
        return c;
    }

    /// Gardıropta henüz açılmamış kostüm: gövdesi soluk, kostümü gölge.
    internal static Canvas Golge(Ayar ayar, Kiyafet kiyafet)
    {
        Canvas c = new Canvas(), k = new Canvas();
        var p = GovdeKur(c, k, new Canvas());
        Giydir(p, k, ayar, kiyafet);
        Brush soluk = Firca("#566B80"), koyu = Firca("#1D2833");
        for (int i = 0; i < p.Length; i++) p[i].Fill = i == 4 || i == 5 ? koyu : soluk;
        foreach (Rectangle r in k.Children) r.Fill = koyu;
        return c;
    }

    /// Hızlı ekleme kutusunun üstünde oturan kopyası, o günkü kıyafetiyle. poz(göz x, göz y, sevinç)
    internal Canvas Kukla(out Action<double, double, bool> poz)
    {
        Canvas c = new Canvas(), k = new Canvas();
        var p = GovdeKur(c, k, new Canvas());
        Giydir(p, k, widget.Ayar, giydigi);
        poz = delegate(double gx, double gy, bool sevinc)
        {
            Canvas.SetLeft(p[4], 4 + gx); Canvas.SetLeft(p[5], 11 + gx);
            Canvas.SetTop(p[4], 2 + gy); Canvas.SetTop(p[5], 2 + gy);
            Canvas.SetTop(p[6], sevinc ? 1 : 4); Canvas.SetTop(p[7], sevinc ? 1 : 4);
        };
        return c;
    }

    /// Kutunun üstündeyken masaüstünde ikinci bir Tiktik görünmesin.
    internal void Sakla(bool sakla) { if (sakla) { ZilBalonKapat(); KostumBalonKapat(); } ((UIElement)pencere.Content).Visibility = sakla && hal != Hal.Tutulu ? Visibility.Hidden : Visibility.Visible; }

    // ---------- dışarıdan çağrılanlar ----------

    public void Goster()
    {
        alan = EkranAlani(null);
        Rect p = widget.PanelYeri; // panel açıksa üstünde, kapalıysa yerde başlar
        x = alan.Right - 90; y = p.IsEmpty ? alan.Bottom : p.Top; Oturt(YerBul());
        Giyin();
        Tasi(); Poz();
        pencere.Show();
        widget.KatmanKur(); // WPF gösterirken "hep üstte"yi kaldırıyor
        oturmaBasi = sonAn = An();
        sonSu = sonAn - 60 * 60; // ilk hatırlatma yarım saat sonra
        Basla(Hal.ElSalla, 2.2);
        muzikBak.Start();
        YilbasiBak();
    }

    public void Kapat() { bitti = true; zilNobet.Stop(); ZilBalonKapat(); KostumBalonKapat(); Hizlan(0); cekmeBak.Stop(); odakSaat.Stop(); tekTik.Stop(); muzikBak.Stop(); yilbasi.Stop(); Ses.Birak(); if (fisek != null) fisek.Kapat(); if (kartopu != null) kartopu.Kapat(); pencere.Close(); }
    public void Giyin() { partide = PartiZamani(Simdi()); giydigi = denenen ?? Kiyafet.Giyilen(widget.Ayar, partide ? new DateTime(2027, 1, 1) : Widget.Bugun(), widget.Bahcesi); Giydir(parca, kiyafet, widget.Ayar, giydigi); Poz(); }
    public void Ipucu(string s)
    {
        var tut = (FrameworkElement)((Grid)pencere.Content).Children[0];
        tut.ToolTip = s;
        AutomationProperties.SetName(tut, widget.Adi + Dil.T(": paneli aç ya da küçült", ": open or close the list"));
    }
    public Point Yeri { get { return new Point(x, y - 15); } }
    public void KatmanYenile() { Widget.KatmaniUygula(hwnd, ustte || widget.HepUstte); }

    /// İşe tik atılınca zıplar, konfeti atar.
    public void Kutla(bool hepsi)
    {
        if (hal == Hal.Tutulu || hal == Hal.Havada || hal == Hal.Balon) return;
        if (hepsi) Soyle(Dil.T("Hepsi bitti!", "All done!"), 4);
        Basla(Hal.Kutla, hepsi ? 2.4 : 1.2);
    }

    /// Panel açılıp kapanınca: içinde kalmasın, üstündeyse düşsün.
    public void PanelDegisti()
    {
        Rect p = widget.PanelYeri;
        if (hal == Hal.Tutulu || hal == Hal.Balon) return;
        if (!p.IsEmpty && x > p.Left - 24 && x < p.Right + 24 && y > p.Top + 2) { x = Sinirla(x, p.Left + 30, p.Right - 30); y = p.Top - 40; vx = vy = 0; Dus(); }
        else if (hal != Hal.Havada && !DestekVar()) Dus();
    }

    // ---------- zaman ----------

    double An() { return saat.Elapsed.TotalSeconds; }
    int aralik;

    /// 0: hareket var, ekranın her yenilenmesinde çalış. Değilse bu kadar ms'de bir bak.
    void Hizlan(int ms)
    {
        aralik = ms;
        kalp.Stop(); Kare.Cikar(Tik);
        if (bitti) return;
        if (ms == 0) Kare.Ekle(Tik);
        else { kalp.Interval = TimeSpan.FromMilliseconds(ms); kalp.Start(); }
    }

    static int Aralik(Hal h)
    {
        switch (h)
        {
            case Hal.Tutulu: case Hal.Havada: case Hal.Yuru: case Hal.Balon: case Hal.Kutla: case Hal.Kartopu: case Hal.Esne: case Hal.Sersem: case Hal.Dans: case Hal.Sevil: case Hal.Top: case Hal.Sula: return 0;
            case Hal.Kurcala: case Hal.ElSalla: case Hal.Uyan: return 110;
            case Hal.Odak: return 300;
            case Hal.Uyu: return 900;
            default: return 220;
        }
    }

    void Basla(Hal h, double s)
    {
        if (h == Hal.Dur && (ZileGec() || OdagaGec() || SulamayaGec() || KostumeGec() || ZarfaGec())) return; // odaktayken her işten sonra masasına döner
        hal = h; sure = s; gecen = 0; kare = -1;
        if (h != Hal.Havada && h != Hal.Tutulu) { aci = acisal = 0; }
        Poz(); Tasi();
        Hizlan(Aralik(h));
        CekmeyiIzle();
    }

    void Tik()
    {
        double an = An(), dt = Math.Min(an - sonAn, 0.05), uzun = Math.Min(an - sonAn, 2);
        sonAn = an;
        if (aralik == 0) dt = Math.Min(Math.Max(1, Math.Round(dt * Kare.Hz)) / Kare.Hz, 0.05); // tam kare sayısı: ölçüm titremesi harekete geçmesin
        if ((ustte || widget.HepUstte) && (GetWindowLong(hwnd, -20) & 8) == 0) { if (widget.HepUstte) widget.KatmanKur(); else KatmanYenile(); } // Windows düşürdüyse geri al
        if (yaziBitis > 0 && an > yaziBitis) { yaziBitis = 0; if (!OdakYaz()) balonYazi.Visibility = Visibility.Collapsed; }

        if (basili && hal != Hal.Tutulu)
        {
            Smg f = Fare();
            if (Math.Abs(f.x - fareBas.x) + Math.Abs(f.y - fareBas.y) > 5 || an - basAn > 0.22) Tut();
            return;
        }
        if (hal == Hal.Tutulu) { Sallan(dt); return; }
        if (hal == Hal.Havada) { Uc(dt); return; }

        // Görünmüyorsa dur; saniyede bir bak. Yürürken pencere altına girdiyse geri döner.
        // Bu bakış her karede yapılmaz, saniyede beş kez yeter.
        if (an - bakisAn > 0.19) { bakisAn = an; kapali = Widget.TamEkranVar() || !Gorunuyor(); }
        if (kapali)
        {
            if (hal == Hal.Kostum && Widget.TamEkranVar()) { Basla(Hal.Dur, 2); return; } // tam ekranda araya girmez, çıkınca yine gösterir
            if (kapaliAn < 0) { kapaliAn = an; if (hal == Hal.Yuru) { yon = -yon; hedefX = x + yon * 260; } }
            if (hal != Hal.Yuru || an - kapaliAn > 5) { if (aralik < 1000) Hizlan(1000); return; }
        }
        else if (kapaliAn >= 0) { kapaliAn = -1; Hizlan(Aralik(hal)); }

        double bos = BosSaniye();
        if (bos > 300) { oturmaBasi = an; if (hal != Hal.Uyu && yerde && hal != Hal.Balon && !Calisiyor && zilBas == null && an > haberBitis) { Basla(Hal.Uyu, 1e9); return; } }
        else if (hal == Hal.Uyu && sure > 1e8 && bos < 3) { Basla(Hal.Uyan, 2); return; }

        if (hal != Hal.Balon && !DestekVar()) { Dus(); return; }
        gecen += hal == Hal.Yuru || hal == Hal.Balon || hal == Hal.Kutla || hal == Hal.Kartopu || hal == Hal.Dans || hal == Hal.Sevil || hal == Hal.Top || hal == Hal.Sula ? dt : uzun;

        switch (hal)
        {
            case Hal.Yuru: Yuru(dt); break;
            case Hal.Balon: BalonlaCik(dt); break;
            case Hal.Dans: DansEt(dt); break;
            case Hal.Zarf: ZarfBekle(uzun); break;
            case Hal.Kostum: KostumBekle(uzun); if (hal != Hal.Kostum) return; break;
            case Hal.Sevil: if (gecen > (kare + 1) * 0.2 && gecen < 1.7) { kare++; Ucur(-22 + zar.Next(45), -34, ".K.K.", "KKKKK", "KKKKK", ".KKK.", "..K.."); } break;
            case Hal.Kartopu: if (kare < 1 && gecen > 0.55) { kare = 1; KartopuAt(); } break;
        }
        if (hal != Hal.Yuru && hal != Hal.Balon && hal != Hal.Havada && gecen >= sure) Bitir();
        else Poz();
    }

    void Bitir()
    {
        switch (hal)
        {
            case Hal.Uyan: Basla(Hal.ElSalla, 2); return;
            case Hal.Dur: Sec(); return;
            default:
                if (sonrakiVar) { sonrakiVar = false; Basla(sonraki, 4); return; }
                Basla(Hal.Dur, 3 + zar.NextDouble() * 7); return;
        }
    }

    /// Sırada ne yapacağını seçer. Çoğu zaman sakin durur.
    void Sec()
    {
        double an = An();
        int s = DateTime.Now.Hour;
        if (ZileGec() || OdagaGec() || KostumeGec() || ZarfaGec()) return;
        if (!widget.Dolassin) { Basla(Hal.Dur, 6); return; }

        // Bir saatten uzun aralıksız oturunca
        if (widget.Hatirlatsin && an - oturmaBasi > 3600 && an - sonEsneme > 3600) { sonEsneme = an; Soyle(Dil.T("Hadi biraz esneyelim", "Let's stretch a bit"), 6); Basla(Hal.Esne, 5); return; }
        // Su işi bitmediyse bir buçuk saatte bir
        if (widget.Hatirlatsin && an - sonSu > 5400 && widget.SuBekliyor) { sonSu = an; Soyle(Dil.T("Su içtin mi?", "Had some water?"), 6); Basla(Hal.Su, 5); return; }

        if (odak == Asama.Mola && zar.NextDouble() < 0.6) { if (zar.Next(2) == 0) Basla(Hal.Cay, 9 + zar.NextDouble() * 6); else Basla(Hal.Top, 0.9 * (6 + zar.Next(6))); return; }
        if (muzik && zar.NextDouble() < 0.65) { Basla(Hal.Dans, 12 + zar.NextDouble() * 12); return; }

        double r = zar.NextDouble();
        bool gece = s >= 1 && s < 7;
        if (gece && r < 0.15) { Basla(Hal.Esne, 2.5); sonraki = Hal.Uyu; sonrakiVar = true; return; }
        r = zar.NextDouble();
        if (widget.CalismaGunu && r < 0.15) { Basla(Hal.Kitap, 7 + zar.NextDouble() * 6); return; }
        r = zar.NextDouble();
        if (ustunde.Tur == 0)
        {
            if (r < 0.36) YuruyeBasla(x + (zar.Next(2) == 0 ? -1 : 1) * (90 + zar.NextDouble() * 420));
            else if (r < 0.52) Basla(Hal.Kurcala, 3 + zar.NextDouble() * 3);
            else if (r < 0.64) KartopuHazirla();
            else if (r < 0.86) { if (!SimgeyeGit()) YuruyeBasla(x - 250 + zar.NextDouble() * 500); }
            else if (r < 0.92 && widget.SuBekliyor) Basla(Hal.Su, 4);
            else Basla(Hal.Otur, 6 + zar.NextDouble() * 7);
        }
        else
        {
            if (r < 0.36) Basla(Hal.Otur, 7 + zar.NextDouble() * 9);
            else if (r < 0.60) { if (!KomsuyaZipla()) YuruyeBasla(ustunde.X1 + zar.NextDouble() * (ustunde.X2 - ustunde.X1)); }
            else if (r < 0.72) KartopuHazirla();
            else if (r < 0.82) Basla(Hal.Kurcala, 3);
            else { kenardanIn = true; YuruyeBasla(x - alan.Left < 120 ? x + 400 : zar.Next(2) == 0 ? x - 400 : x + 400); }
        }
    }

    // ---------- yürüme ve yerler ----------

    void YuruyeBasla(double hx)
    {
        hedefX = kenardanIn ? hx : Sinirla(hx, ustunde.X1, ustunde.X2);
        if (Math.Abs(hedefX - x) < 12) { kenardanIn = false; Basla(Hal.Dur, 2); return; }
        yon = hedefX > x ? 1 : -1;
        x = Math.Round(x);
        Basla(Hal.Yuru, 60);
    }

    /// Saniyede 65 piksele en yakın, her adımı eşit sayıda kareye düşen hız (144 Hz'de iki karede bir piksel).
    readonly double yuruHizi = Kare.Hz / Math.Max(1, Math.Round(Kare.Hz / 65.0));

    void Yuru(double dt)
    {
        x += yon * yuruHizi * dt;
        if (kenardanIn && (x < ustunde.X1 - 8 || x > ustunde.X2 + 8)) { kenardanIn = false; vx = yon * 70; vy = -120; Dus(); return; }
        if (!kenardanIn && (x < ustunde.X1 || x > ustunde.X2)) { x = Sinirla(x, ustunde.X1, ustunde.X2); hedefX = x; }
        Tasi();
        if ((hedefX - x) * yon <= 0 || gecen > 25)
        {
            if (balonVar) { BalonaBin(); return; }
            kenardanIn = false; Bitir();
        }
    }

    Yer Zemin()
    {
        var z = new Yer { X1 = alan.Left + 26, X2 = alan.Right - 26, Y = alan.Bottom, Tur = 0 };
        Rect p = widget.PanelYeri;
        if (!p.IsEmpty && p.IntersectsWith(alan)) z.X2 = p.Left - 28; // açık panel duvar gibidir
        return z;
    }

    List<Yer> Yerler()
    {
        var l = new List<Yer>();
        Rect p = widget.PanelYeri;
        if (!p.IsEmpty) l.Add(new Yer { X1 = p.Left + 22, X2 = p.Right - 22, Y = p.Top, Tur = 1 });
        foreach (var s in SimgeleriAl()) l.Add(SimgeYeri(s));
        l.Add(Zemin());
        return l;
    }

    static Yer SimgeYeri(Rect s) { return new Yer { X1 = s.Left + 4, X2 = s.Right - 4, Y = s.Top + 3, Tur = 2 }; }

    List<Rect> SimgeleriAl()
    {
        if (An() - simgeAn > (hal == Hal.Havada || hal == Hal.Yuru && ustunde.Tur != 2 ? 30 : 4)) // hareket sırasında okuyup takılmasın
        {
            simgeAn = An();
            simgeler = Simgeler.Oku().Select(r => Simgeler.Cevir(r)).Select(r => new Rect(r.X / olcek, r.Y / olcek, r.Width / olcek, r.Height / olcek)).Where(r => alan.Contains(r) && r.Top - alan.Top > 50).ToList(); // en üsttekinin üstüne sığmaz
        }
        return cekilen.IsEmpty ? simgeler : simgeler.Where(r => r != cekilen).ToList();
    }

    Yer YerBul() { return Yerler().Where(p => x >= p.X1 - 12 && x <= p.X2 + 12 && p.Y >= y - 6).OrderBy(p => p.Y).DefaultIfEmpty(Zemin()).First(); }
    void Oturt(Yer p) { ustunde = p; y = p.Y; yerde = true; vx = vy = 0; }

    /// Altındaki şey hâlâ orada mı: simge taşınmış, panel küçülmüş olabilir.
    bool DestekVar()
    {
        if (ustunde.Tur == 0)
        {
            ustunde = Zemin();
            if (x > ustunde.X2 + 40) { PanelDegisti(); return true; } // panel altında kaldı
            if (Math.Abs(y - ustunde.Y) > 1) { y = ustunde.Y; Tasi(); }
            return true;
        }
        if (ustunde.Tur == 1)
        {
            Rect p = widget.PanelYeri;
            if (p.IsEmpty) return false;
            double fark = p.Top - ustunde.Y;
            ustunde.Y = p.Top; ustunde.X1 = p.Left + 22; ustunde.X2 = p.Right - 22;
            if (fark != 0) { y = p.Top; Tasi(); }
            return true;
        }
        return SimgeleriAl().Any(s => { var q = SimgeYeri(s); return Math.Abs(q.Y - ustunde.Y) < 2 && Math.Abs(q.X1 - ustunde.X1) < 2; });
    }

    // ---------- altından klasör çekilmesi ----------
    // Windows sürüklenen simgeyi bırakılana kadar eski yerinde bildirir; bu yüzden farenin çekme hareketine bakılır.

    readonly DispatcherTimer cekmeBak = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
    Rect cekilen = Rect.Empty, basilan = Rect.Empty;
    Smg basilanYer; bool tusVardi; double birakmaAn = -1;

    /// Yalnız bir simgenin üstündeyken çalışır.
    void CekmeyiIzle()
    {
        bool gerek = !bitti && (yerde && ustunde.Tur == 2 || !cekilen.IsEmpty);
        if (gerek == cekmeBak.IsEnabled) return;
        if (gerek) { tusVardi = TusBasili(); basilan = Rect.Empty; cekmeBak.Start(); } else cekmeBak.Stop();
    }

    void CekmeBak()
    {
        bool tus = TusBasili();
        Smg f = Fare();
        double fx = f.x / olcek, fy = f.y / olcek;
        if (tus && !tusVardi)
        {
            basilanYer = f; birakmaAn = -1; cekilen = Rect.Empty; basilan = Rect.Empty;
            if (MasaustuMu(fx, fy)) // simgenin resmi ve altındaki adı
                basilan = simgeler.Where(r => fx > r.Left - 12 && fx < r.Right + 12 && fy > r.Top - 2 && fy < r.Bottom + 36).DefaultIfEmpty(Rect.Empty).First();
        }
        if (tus && cekilen.IsEmpty && !basilan.IsEmpty && Math.Abs(f.x - basilanYer.x) + Math.Abs(f.y - basilanYer.y) > 8)
        {
            cekilen = basilan;
            Rect r = cekilen;
            if (yerde && ustunde.Tur == 2 && Math.Abs(SimgeYeri(r).X1 - ustunde.X1) < 2 && Math.Abs(SimgeYeri(r).Y - ustunde.Y) < 2) { vx = vy = 0; Dus(); }
        }
        if (!tus && tusVardi && !cekilen.IsEmpty) birakmaAn = An();
        tusVardi = tus;
        if (birakmaAn >= 0 && An() - birakmaAn > 0.35) { birakmaAn = -1; cekilen = Rect.Empty; simgeAn = -99; } // yeni yerini oku
        CekmeyiIzle();
    }

    bool SimgeyeGit()
    {
        var l = SimgeleriAl().Where(s => MasaustuMu(s.Left + s.Width / 2, s.Top - 12) && MasaustuMu(s.Left + s.Width / 2, s.Top + 20)).ToList();
        if (l.Count == 0) return false;
        var h = SimgeYeri(l[zar.Next(l.Count)]);
        balonHedefY = h.Y; balonVar = true;
        double hx = Sinirla((h.X1 + h.X2) / 2, ustunde.X1, ustunde.X2);
        balonX = (h.X1 + h.X2) / 2;
        if (Math.Abs(hx - x) < 14) BalonaBin(); else YuruyeBasla(hx);
        return true;
    }

    double balonX;
    void BalonaBin() { balonVar = false; yerde = false; Basla(Hal.Balon, 60); }

    void BalonlaCik(double dt)
    {
        y -= 95 * dt;
        x += (balonX - x) * Math.Min(1, dt * 0.8);
        aci = Math.Sin(gecen * 1.8) * 5;
        Tasi();
        if (y < balonHedefY - 26 || y < alan.Top + 40)
        {
            Patlat(8, "#C8443C");
            x = balonX; vx = 0; vy = 0; Dus();
        }
    }

    bool KomsuyaZipla()
    {
        var l = Yerler().Where(p => p.Tur == 2 && Math.Abs((p.X1 + p.X2) / 2 - x) < 150 && Math.Abs(p.Y - y) < 130
            && (Math.Abs(p.Y - y) > 3 || Math.Abs((p.X1 + p.X2) / 2 - x) > 40)).ToList();
        if (l.Count == 0) return false;
        var h = l[zar.Next(l.Count)];
        double dx = (h.X1 + h.X2) / 2 - x, dy = h.Y - y, yuk = Math.Max(34, 34 - dy);
        vy = -Math.Sqrt(2 * Yercekimi * yuk);
        vx = dx / ((-vy + Math.Sqrt(Math.Max(0, vy * vy + 2 * Yercekimi * dy))) / Yercekimi);
        yon = dx >= 0 ? 1 : -1;
        Dus();
        return true;
    }

    // ---------- hava ----------

    void Dus() { yerde = false; balonVar = false; sonrakiVar = false; SimgeleriAl(); Basla(Hal.Havada, 30); }

    void Uc(double dt)
    {
        gecen += dt;
        double eskiY = y;
        vy = Math.Min(vy + Yercekimi * dt, 2600);
        x += vx * dt; y += vy * dt;
        aci += acisal * dt;

        // duvarlar ve tavan
        double sol = alan.Left + 24, sag = alan.Right - 24, tavan = alan.Top + 32;
        bool carpti = false; double hiz = 0;
        if (x < sol) { x = sol; hiz = Math.Abs(vx); vx = hiz * 0.6; carpti = true; }
        if (x > sag) { x = sag; hiz = Math.Abs(vx); vx = -hiz * 0.6; carpti = true; }
        if (y < tavan && vy < 0) { y = tavan; hiz = Math.Abs(vy); vy = hiz * 0.4; carpti = true; }
        Rect p = widget.PanelYeri;
        if (!p.IsEmpty && y > p.Top + 14 && x > p.Left - 24 && x < p.Right + 24) { hiz = Math.Abs(vx); x = p.Left - 24; vx = -hiz * 0.5; carpti = true; }
        if (carpti && hiz > 250) { acisal = -acisal * 0.7 + vx * 0.15; Patlat(4, "#A8A59B"); if (hiz > 1500) sersem = true; }

        if (vy > 0)
        {
            foreach (var q in Yerler())
            {
                if (eskiY > q.Y + 1 || y < q.Y || (q.Tur != 0 && (x < q.X1 - 10 || x > q.X2 + 10))) continue;
                y = q.Y;
                if (vy > 420) // seker
                {
                    if (vy > 2150) sersem = true;
                    vy = -vy * 0.38; vx *= 0.7; acisal = vx * 0.6; Patlat(4, "#A8A59B");
                    break;
                }
                Oturt(q);
                if (ustunde.Tur != 0) x = Sinirla(x, q.X1, q.X2);
                UstteYap(false);
                bool s = sersem; sersem = false;
                if (sevBekliyor) { sevBekliyor = false; Basla(Hal.Sevil, 2.4); return; }
                Basla(s ? Hal.Sersem : Hal.Dur, s ? 2.2 : 1.5);
                return;
            }
        }
        if (gecen > 20) { Oturt(Zemin()); UstteYap(false); Basla(Hal.Dur, 2); return; }
        Tasi(); Poz();
    }
    bool sersem;

    // ---------- tutma ----------

    void Tut()
    {
        yerde = false; balonVar = false; sonrakiVar = false; kenardanIn = false; sersem = false;
        balonYazi.Visibility = Visibility.Collapsed;
        iz.Clear(); sarkacVx = 0; acisal = 0; aci = 0;
        UstteYap(true);
        Smg f = Fare();
        sonFx = f.x / olcek; sonFy = f.y / olcek; hizY = 0; tutulanEkran = EkranNo(f);
        Basla(Hal.Tutulu, 1e9);
    }
    double sonFx, sonFy, hizY;
    IntPtr tutulanEkran;
    static IntPtr EkranNo(Smg f) { return MonitorFromPoint(f, 2); }

    /// Ölçekleri farklı ekranların arasında koordinat birden atlar; bu atlama hız sayılmasın.
    void EkranSiniri(Smg f, double dt)
    {
        IntPtr e = EkranNo(f);
        if (e == tutulanEkran) return;
        tutulanEkran = e;
        double kx = f.x / olcek - sonFx - sarkacVx * dt, ky = f.y / olcek - sonFy - hizY * dt;
        if (Math.Abs(kx) + Math.Abs(ky) < 40) return;
        sonFx += kx; sonFy += ky;
        foreach (var i in iz) { i[1] += kx; i[2] += ky; }
    }

    /// Fareye tutunmuş sarkaç: fare sola giderse gövde sağda kalır, durunca sallanarak durulur.
    void Sallan(double dt)
    {
        if (dt <= 0) return;
        Smg f = Fare();
        EkranSiniri(f, dt);
        double fx = f.x / olcek, fy = f.y / olcek;
        double oran = 1 - Math.Exp(-dt / 0.027); // her kare hızında aynı yumuşaklık
        double yvx = sarkacVx + ((fx - sonFx) / dt - sarkacVx) * oran, yvy = hizY + ((fy - sonFy) / dt - hizY) * oran;
        double ax = Sinirla((yvx - sarkacVx) / dt, -22000, 22000), ay = Sinirla((yvy - hizY) / dt, -9000, 9000);
        sarkacVx = yvx; hizY = yvy; sonFx = fx; sonFy = fy;

        const double boy = 62;
        double surtunme = Sinirla(yvx * 1.6, -2200, 2200); // sabit hızda çekerken de geride kalır
        for (int i = 0; i < 4; i++)
        {
            double t = aci * Math.PI / 180, h = dt / 4;
            double a = (-Math.Max(200, Yercekimi - ay) * Math.Sin(t) + (ax * 0.6 + surtunme) * Math.Cos(t)) / boy * 0.55 * 180 / Math.PI;
            acisal += a * h; acisal *= Math.Exp(-3.0 * h);
            aci += acisal * h;
        }
        if (aci > 88) { aci = 88; acisal = -Math.Abs(acisal) * 0.3; }
        if (aci < -88) { aci = -88; acisal = Math.Abs(acisal) * 0.3; }

        x = fx; y = fy + Tutma;
        gecen += dt;
        iz.Enqueue(new[] { An(), fx, fy }); while (iz.Count > 1 && An() - iz.Peek()[0] > 0.09) iz.Dequeue();
        Tasi(); Poz();
    }

    void Firlat()
    {
        double[] a = iz.Count > 0 ? iz.Peek() : new[] { An(), sonFx, sonFy };
        double t = Math.Max(0.016, An() - a[0]);
        Smg f = Fare();
        EkranSiniri(f, 0.016);
        vx = Sinirla((f.x / olcek - a[1]) / t, -3200, 3200);
        vy = Sinirla((f.y / olcek - a[2]) / t, -2600, 2600);
        // Hangi ekranda bırakıldıysa orada yaşar
        alan = EkranAlani(new Point(f.x, f.y)); simgeAn = -99;
        // Sarkaçtan gövde merkezine dön: ayak noktası dönüşten etkilenmesin
        double r = aci * Math.PI / 180;
        x += -Math.Sin(r) * (Tutma - 15); y += (Math.Cos(r) - 1) * (Tutma - 15);
        x = Sinirla(x, alan.Left + 25, alan.Right - 25); y = Sinirla(y, alan.Top + 33, alan.Bottom - 1);
        acisal = Sinirla(vx * 0.45, -900, 900);
        if (Math.Abs(vx) > 60) yon = vx > 0 ? 1 : -1;
        Dus();
    }

    void UstteYap(bool u) { if (ustte == u) return; ustte = u; KatmanYenile(); }

    // ---------- tıklama ve sevilme ----------

    readonly DispatcherTimer tekTik = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
    bool cift, sevBekliyor; double panelAn = -9;

    /// Tek tık paneli açar; ikincisi gelirse sevilir, panel olduğu gibi kalır.
    void Tiklandi()
    {
        if (!cift && odak == Asama.Bekleme) { OdakBaslat(); return; }
        if (!cift && hal == Hal.Zarf) { widget.KartAc(); return; }
        if (!cift) { tekTik.Stop(); tekTik.Start(); return; }
        if (An() - panelAn < 0.7) { panelAn = -9; widget.PanelDegistir(); } // yavaş çift tık: paneli geri al
        if (hal == Hal.Havada) sevBekliyor = true; else if (hal != Hal.Balon) Basla(Hal.Sevil, 2.4); else Hizlan(0);
    }

    // ---------- müzik ----------

    readonly DispatcherTimer muzikBak = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
    bool muzik;
    double vurus, ortDuzey, sonVurus, sesAn, dansEgim; int vurusSay;

    /// 5 saniyede bir müzik programı çalıyor mu diye bakar. Tarayıcıdaki videolara dans etmez.
    void MuzikBak()
    {
        if (hal == Hal.Dans) return; // dans ederken kendisi dinliyor
        if (!widget.DansEtsin) { muzik = false; Ses.Birak(); return; }
        if (kapaliAn >= 0 || hal == Hal.Uyu || hal == Hal.Tutulu || !widget.Dolassin) { Ses.Birak(); return; }
        if (!Ses.Bul() || Ses.Duzey() < 0.004) { muzik = false; return; }
        if (!muzik) MuzikVar();
    }

    void MuzikVar()
    {
        muzik = true;
        if (hal == Hal.Dur || hal == Hal.Otur || hal == Hal.Kurcala || hal == Hal.Kitap) Basla(Hal.Dans, 12 + zar.NextDouble() * 12);
    }

    void DansEt(double dt)
    {
        double an = An(), d = Ses.Duzey();
        if (kare < 0) { kare = 0; sesAn = sonVurus = an; ortDuzey = d; vurus = 0; dansEgim = 0; }
        // Ses ortalamanın üstüne sıçrayınca vuruş say; ritim yakalanamazsa kendi temposuyla gider
        if (an - sonVurus > 0.28 && (d > ortDuzey * 1.3 && d > 0.01 || an - sonVurus > 0.62))
        {
            sonVurus = an; vurus = 1; vurusSay++;
            if (vurusSay % 3 == 0) { string c = "MKGLY".Substring(zar.Next(5), 1); Ucur(zar.Next(2) == 0 ? -34 : 26, -34, ".BBB".Replace("B", c), ".B.B".Replace("B", c), ".B.B".Replace("B", c), "BBBB".Replace("B", c), "BBB.".Replace("B", c)); }
        }
        ortDuzey += (d - ortDuzey) * (1 - Math.Exp(-dt / 0.5));
        vurus *= Math.Exp(-dt / 0.13);
        dansEgim += ((vurusSay % 2 == 0 ? 7 : -7) - dansEgim) * (1 - Math.Exp(-dt / 0.07));
        if (d > 0.004) sesAn = an;
        if (an - sesAn > 1.5 || !widget.DansEtsin) { muzik = false; Basla(Hal.Dur, 2); }
    }

    /// Yukarı süzülen küçük resim: kalp, nota.
    void Ucur(double ox, double oy, params string[] satirlar)
    {
        if (isik.Children.Count > 40) return;
        var c = new Canvas { RenderTransform = new ScaleTransform(2, 2) };
        Kiyafet.Ekle(c, 0, 0, satirlar);
        isik.Children.Add(c);
        double bas = An(), faz = zar.NextDouble() * 6;
        Action adim = null;
        adim = delegate
        {
            double t = An() - bas;
            Canvas.SetLeft(c, Math.Round(AyakX + ox + Math.Sin(t * 4 + faz) * 5)); Canvas.SetTop(c, Math.Round(AyakY + oy - 42 * t));
            c.Opacity = t < 0.9 ? 1 : Math.Max(0, 1 - (t - 0.9) / 0.5);
            if (t > 1.4 || bitti) { Kare.Cikar(adim); isik.Children.Remove(c); }
        };
        adim(); Kare.Ekle(adim);
    }

    // ---------- yılbaşı ----------

    internal static Func<DateTime> DenemeSaati;
    internal static DateTime Simdi() { return DenemeSaati != null ? DenemeSaati() : DateTime.Now; }
    readonly DispatcherTimer yilbasi = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
    Fisek fisek; int kutlananYil, sonSayi = -1; bool partide;

    /// 31 Aralık 18:00'den yılbaşı sabahı 04:00'e kadar parti şapkası.
    static bool PartiZamani(DateTime n) { return n.Month == 12 && n.Day == 31 && n.Hour >= 18 || n.Month == 1 && n.Day == 1 && n.Hour < 4; }

    /// Dakikada bir çağrılır; yılın yalnız son iki dakikasında ve yılbaşı gecesi hızlı bakmaya başlar.
    public void YilbasiBak()
    {
        DateTime n = Simdi();
        if (PartiZamani(n) != partide) Giyin();
        bool gece = n.Month == 12 && n.Day == 31 && n.Hour == 23 && n.Minute >= 57 || n.Month == 1 && n.Day == 1 && n.Hour < 4 && kutlananYil != n.Year;
        if (gece && !yilbasi.IsEnabled && fisek == null) yilbasi.Start();
    }

    void YilbasiAdim()
    {
        DateTime n = Simdi();
        if (fisek != null)
        {
            if (fisek.Bitti) { fisek = null; yilbasi.Stop(); UstteYap(false); }
            return;
        }
        bool tutmus = hal == Hal.Tutulu || hal == Hal.Havada || hal == Hal.Balon;
        if (n.Month == 12)
        {
            int kalan = (int)Math.Ceiling((new DateTime(n.Year + 1, 1, 1) - n).TotalSeconds);
            if (kalan > 10 || kalan == sonSayi || Widget.TamEkranVar()) return;
            sonSayi = kalan;
            if (!tutmus) { UstteYap(true); Basla(Hal.Dur, 3); }
            Soyle(kalan.ToString(), 1.5);
            return;
        }
        if (n.Hour >= 4 || n.Month != 1 || n.Day != 1) { yilbasi.Stop(); return; }
        if (Widget.TamEkranVar() || DenemeSaati == null && BosSaniye() > 300) return; // oyunda ya da uzaktaysa dönünce patlat
        kutlananYil = n.Year;
        UstteYap(true);
        if (!tutmus) Basla(Hal.Kutla, 20);
        Soyle(Dil.T("Mutlu yıllar!", "Happy New Year!"), 20);
        fisek = Fisek.Baslat(x, Math.Min(alan.Bottom, y), alan, 18);
    }

    // ---------- kartopu ----------

    void KartopuHazirla()
    {
        yon = x - alan.Left < 260 ? 1 : alan.Right - x < 260 ? -1 : zar.Next(2) == 0 ? 1 : -1;
        Basla(Hal.Kartopu, 1.3);
    }

    void KartopuAt()
    {
        if (kartopu == null) kartopu = new Kartopu(widget);
        double taban = Zemin().Y;
        kartopu.At(x + yon * 24, y - 26, yon * (190 + zar.NextDouble() * 160), -260 - zar.NextDouble() * 160, taban, olcek, alan);
    }

    // ---------- çizim ----------

    void Soyle(string s, double sn) { yazi.Text = s; yazi.FontSize = 12; balonYazi.Visibility = BalonluHal ? Visibility.Collapsed : Visibility.Visible; yaziBitis = An() + sn; }

    void Poz()
    {
        double t = gecen, egim = aci, kaydir = 0, sx = 1, sy = 1;
        double skx = 0, sky = 4, skh = 2, sax = 14, say = 4, sah = 2;
        double gozH = 2, gozY = 2, gozX = 0; bool gozGizle = false;
        string e = "";
        for (int i = 0; i < 4; i++) { Koy(bacak[i], BacakX[i], 8, 1, 2); }

        switch (hal)
        {
            case Hal.Dur:
            case Hal.Otur:
                Smg f = Fare();
                gozX = (f.x / olcek - x) * yon > 40 ? 1 : (f.x / olcek - x) * yon < -40 ? -1 : 0;
                if (An() - sonKirpma > 5) { gozH = 0.5; gozY = 3; sonKirpma = An() + zar.NextDouble() * 2; }
                if (hal == Hal.Otur)
                {
                    kaydir = 6; // simgenin kenarına oturur, bacakları sarkar
                    if (ustunde.Tur == 0) { kaydir = 3; for (int i = 0; i < 4; i++) Koy(bacak[i], BacakX[i], 8, 1, 1); }
                    else { int s = (int)(t * 1.6) % 2; Koy(bacak[0], 3, 8, 1, s == 0 ? 2 : 1); Koy(bacak[2], 10, 8, 1, s == 0 ? 2 : 1); Koy(bacak[1], 5, 8, 1, s == 0 ? 1 : 2); Koy(bacak[3], 12, 8, 1, s == 0 ? 1 : 2); }
                }
                if (hal == Hal.Dur && widget.YayinYakin) e = "kamera";
                break;
            case Hal.Yuru:
                gozX = 1;
                int k = (int)(t * 7) % 2;
                Koy(bacak[k], BacakX[k], 8, 1, 1); Koy(bacak[k + 2], BacakX[k + 2], 8, 1, 1);
                sky = k == 0 ? 4 : 3.67; say = k == 0 ? 3.67 : 4;
                if (widget.YayinYakin) e = "kamera"; else if (balonVar) e = "";
                break;
            case Hal.Kurcala:
                gozX = 1; gozY = 3; e = "anahtar";
                bool v = (int)(t * 4) % 2 == 0;
                say = v ? 3 : 5;
                if (v && (int)(t * 4) % 4 == 0) Patlat(2, "#E9B949", 26, -4);
                break;
            case Hal.Kartopu:
                gozX = 1;
                if (t < 0.55) { e = "kartopu"; say = 1; sah = 3; egim = -6 * yon; } else if (t < 0.8) { sax = 14; say = 5; egim = 8 * yon; }
                break;
            case Hal.Su:
                e = t % 2.4 < 1.4 ? "bardakAgiz" : "bardak"; say = e == "bardakAgiz" ? 3 : 4; if (e == "bardakAgiz") { gozH = 0.5; gozY = 3; egim = -7 * yon; }
                break;
            case Hal.Kitap:
                e = "kitap"; gozY = 3; gozX = (int)(t * 1.2) % 3 - 1; sky = say = 5;
                break;
            case Hal.Esne:
                skh = sah = 5; sky = say = 0; gozH = 0.5; gozY = 3; sy = 1 + 0.12 * Math.Sin(Math.Min(1, t / 1.5) * Math.PI / 2); egim = Math.Sin(t * 1.6) * 7;
                e = "agiz";
                break;
            case Hal.Uyu:
                gozH = 0.5; gozY = 3; kaydir = 3; e = (int)(t / 0.9) % 2 == 0 ? "z1" : "z2";
                for (int i = 0; i < 4; i++) Koy(bacak[i], BacakX[i], 8, 1, 1);
                break;
            case Hal.Uyan: // gözlerini ovuşturur
                bool o = (int)(t * 5) % 2 == 0;
                skx = o ? 3 : 4; sky = 2; sax = o ? 11 : 10; say = 2; gozGizle = true;
                break;
            case Hal.ElSalla:
                sax = (int)(t * 5) % 2 == 0 ? 14 : 15; say = 0; sah = 4;
                break;
            case Hal.Kutla:
                skh = sah = 4; sky = say = 0; gozH = 1; gozY = 2;
                kaydir = -Math.Abs(Math.Sin(t * 7)) * 18;
                if (kare < 0) { kare = 0; Patlat(14, null); }
                else if (t > 1.2 && kare == 0) { kare = 1; Patlat(14, null); }
                break;
            case Hal.Dans:
                e = "kulaklik"; egim = dansEgim; sy = 1 - 0.13 * vurus; sx = 1 + 0.07 * vurus;
                bool sag = vurusSay % 2 == 0, iki = vurusSay % 8 >= 6;
                if (sag || iki) { say = 0; sah = 4; } if (!sag || iki) { sky = 0; skh = 4; }
                Koy(bacak[sag ? 0 : 3], BacakX[sag ? 0 : 3], 8, 1, vurus > 0.3 ? 1 : 2);
                if (vurusSay % 8 >= 4) { gozH = 0.5; gozY = 3; } else gozX = sag ? 1 : -1;
                break;
            case Hal.Sevil:
                e = "sevinc"; gozGizle = true; egim = Math.Sin(t * 9) * 5; kaydir = -Math.Abs(Math.Sin(t * 6)) * 5;
                break;
            case Hal.Odak: // masada yazar, arada durup düşünür
                e = "masa"; kaydir = -9;
                for (int i = 0; i < 4; i++) Koy(bacak[i], BacakX[i], 8, 1, 0);
                bool dusun = t % 11 > 9;
                int yaz = dusun ? 0 : (int)(t / 0.3) % 2;
                skx = 1; sax = 12 - yaz;
                gozY = dusun ? 1 : 3; gozX = dusun ? 1 : 0;
                if (t % 5 < 0.3 && !dusun) { gozH = 0.5; gozY = 4; }
                break;
            case Hal.Cay:
                e = (int)(t / 0.6) % 2 == 0 ? "cay1" : "cay2"; say = 3; gozGizle = true;
                break;
            case Hal.Top: // topu başında sektirir
                if (kare < 0) { kare = 0; topAlt = BasUstu() - 4; }
                double ucus = t / 0.9 % 1, boy = 4 * ucus * (1 - ucus);
                e = "top"; sky = say = 1; gozY = 1; kaydir = -6 * Math.Max(0, 1 - boy * 3);
                topY = Math.Round(Math.Max(topAlt - 9 * boy, -25));
                break;
            case Hal.Sula:
                gozX = 1;
                SulaPoz(t, ref e, ref kaydir, ref say, ref gozY);
                if (say != 4) sky = say;
                break;
            case Hal.Zarf: // zarfı uzatır, arada sallar
                e = "zarf"; int zs = t % 3 < 1.4 ? (int)(t / 0.35) % 2 : 0; say = 3 - zs;
                Smg zf = Fare(); gozX = (zf.x / olcek - x) * yon < -40 ? -1 : 1;
                if (t % 5 > 4.7) { gozH = 0.5; gozY = 3; }
                break;
            case Hal.Kostum: KostumPoz(t, ref sky, ref say, ref kaydir, ref gozX); break;
            case Hal.Hatirlat: ZilPoz(t, ref e, ref say, ref kaydir, ref gozX); break;
            case Hal.Balon:
                e = "balon"; sax = 9; say = -2; sah = 3; skx = 5; sky = -2; skh = 3; gozX = 1;
                break;
            case Hal.Havada:
                sky = say = 1; skh = sah = 3; gozH = 3; gozY = 1;
                for (int i = 0; i < 4; i++) Koy(bacak[i], BacakX[i] + (i < 2 ? -1 : 1), 8, 1, 2);
                break;
            case Hal.Tutulu: // iki eliyle fareye tutunur, ayakları çırpınır
                skx = 5.5; sax = 8.5; sky = say = -6; skh = sah = 7; gozH = 3; gozY = 1;
                double cirp = Math.Min(1, (Math.Abs(acisal) + Math.Abs(sarkacVx) * 0.3) / 160);
                int c = (int)(t * (4 + 8 * cirp));
                for (int i = 0; i < 4; i++) Koy(bacak[i], BacakX[i] + ((c + i) % 2 == 0 ? 0 : (i < 2 ? -1 : 1) * (cirp > 0.2 ? 1 : 0)), 8, 1, (c + i) % 2 == 0 ? 2 : 1.4);
                if (cirp < 0.05 && (int)(t * 1.2) % 4 == 3) { gozH = 0.5; gozY = 3; } // sıkıca yumar
                break;
            case Hal.Sersem:
                gozGizle = true; e = "sersem"; egim = Math.Sin(t * 7) * 6;
                break;
        }

        if (hal != Hal.Sula) BitkiGizle();
        if (hal != Hal.Zarf) ZarfYazisiKalk();
        if (hal != Hal.Hatirlat && zilBalonu != null) ZildenCik();
        if (hal != Hal.Kostum && denenen != null) KostumdenCik();
        Koy(solKol, skx, sky, 2, skh); Koy(sagKol, sax, say, 2, sah);
        Koy(solGoz, 4 + gozX, gozY, 1, gozH); Koy(sagGoz, 11 + gozX, gozY, 1, gozH);
        solGoz.Visibility = sagGoz.Visibility = gozGizle ? Visibility.Hidden : Visibility.Visible;
        if (e != esyaAdi) { esyaAdi = e; EsyaCiz(esya, e); }
        if (e == "masa") Oynat(sax - 12, 0); else if (e == "top") Oynat(0, topY); else if (e == "zarf") Oynat(0, say - 3);

        var m = Matrix.Identity;
        m.Translate(-8, -10);
        m.Scale(B * yon * sx, B * sy);
        if (hal == Hal.Tutulu) m.RotateAt(egim, 0, -Tutma); else m.RotateAt(egim, 0, hal == Hal.Havada ? -15 : 0);
        m.Translate(AyakX, AyakY + kaydir);
        if (!(govde.RenderTransform is MatrixTransform) || ((MatrixTransform)govde.RenderTransform).Matrix != m) govde.RenderTransform = new MatrixTransform(m);
    }

    double topAlt, topY;

    static void EsyaCiz(Canvas esya, string e)
    {
        esya.Children.Clear();
        switch (e)
        {
            case "anahtar": Kiyafet.Ekle(esya, 16, 3, "T.T", "TTT", ".T.", ".T.", ".T."); break;
            case "kartopu": Kiyafet.Ekle(esya, 14, -2, "BB", "BB"); break;
            case "bardak": Kiyafet.Ekle(esya, 15, 2, "B.B", "BMB", "BMB", "BBB"); break;
            case "bardakAgiz": Kiyafet.Ekle(esya, 13, 1, "B.B", "BMB", "BMB", "BBB"); break;
            case "kitap": Kiyafet.Ekle(esya, 3, 5, "MMMMMMMMMM", "MBBBMMBBBM", "MBBBMMBBBM", "MMMMMMMMMM"); break;
            case "kamera": Kiyafet.Ekle(esya, 15, 2, ".KD..", "DDDDD", "DCCDD", "DDDDD"); break;
            case "agiz": Kiyafet.Ekle(esya, 7, 4, "SS", "SS"); break;
            case "kulaklik": Kiyafet.Ekle(esya, 1, 1, "DD..........DD", "DM..........MD", "DM..........MD", "DD..........DD"); break;
            case "sevinc": Kiyafet.Ekle(esya, 3, 2, ".S......S.", "S.S....S.S", "..........", "PP......PP"); break;
            case "masa":
                Kiyafet.Ekle(esya, -3, 9, "AAAAAAAAAAAAAAAAAAAAAA", ".NNNNNNNNNNNNNNNNNNNN.", ".N..................N.", ".N..................N.");
                Kiyafet.Ekle(esya, 3, 8, "BBBBBBBB");
                Kiyafet.Ekle(esya, -3, 3, ".YY.", "YYYY", ".T..", ".T..", ".T..", "TTT.");
                Kiyafet.Ekle(esya, 15, 6, "KKK", "MMM", "GGG");
                OynakParca(esya, 11, 5, "..K", ".K.", "S.."); break;
            case "cay1": Kiyafet.Ekle(esya, 16, 1, "KNKK", "KKKK", "KKK."); Kiyafet.Ekle(esya, 16, -3, "T.", ".T", "T."); Kiyafet.Ekle(esya, 3, 3, "SSS....SSS"); break;
            case "cay2": Kiyafet.Ekle(esya, 16, 1, "KNKK", "KKKK", "KKK."); Kiyafet.Ekle(esya, 16, -3, ".T", "T.", ".T"); Kiyafet.Ekle(esya, 3, 3, "SSS....SSS"); break;
            case "top": OynakParca(esya, 6, 0, ".KK.", "KBKK", "KKKK", ".KK."); break;
            case "sula1": Kiyafet.Ekle(esya, 15, 1, ".....M.", "MMMMM..", "MMMM...", ".MMM..."); Kiyafet.Ekle(esya, 21, 1, "....", ".C..", "..C.", "....", "...C"); break;
            case "sula2": Kiyafet.Ekle(esya, 15, 1, ".....M.", "MMMMM..", "MMMM...", ".MMM..."); Kiyafet.Ekle(esya, 21, 1, "C...", "..C.", "....", "...C"); break;
            case "zarf": OynakParca(esya, 14, 0, "BBBBBBBBB", "BTBBBBBTB", "BBTBBBTBB", "BBBTKTBBB", "BBBBKBBBB", "BBBBBBBBB"); break;
            case "zil1": Kiyafet.Ekle(esya, 15, -4, "..Y..", ".YYY.", ".YYY.", "YYYYY", "..N.."); Kiyafet.Ekle(esya, 13, -6, "T..", "..T"); break;
            case "zil2": Kiyafet.Ekle(esya, 16, -4, "..Y..", ".YYY.", ".YYY.", "YYYYY", "..N.."); Kiyafet.Ekle(esya, 21, -4, "T..", "..T", "T.."); break;
            case "z1": Kiyafet.Ekle(esya, 15, -4, "BBB", ".B.", "BBB"); break;
            case "z2": Kiyafet.Ekle(esya, 15, -3, "BBB", ".B.", "BBB"); Kiyafet.Ekle(esya, 18, -9, "BBBB", "..B.", ".B..", "BBBB"); break;
            case "sersem": Kiyafet.Ekle(esya, 3, 1, "S.S..S.S", ".S....S.", "S.S..S.S"); break;
            case "balon": Kiyafet.Ekle(esya, 4, -16, "..KKKK..", ".KKBKKK.", "KKBKKKKK", "KKKKKKKK", "KKKKKKKK", ".KKKKKK.", "..KKKK..", "...KK...", "....T...", "....T...", "....T...", "....T...", "....T...", "....T..."); break;
        }
    }

    /// Kısa süren küçük parçalar: konfeti, toz, kıvılcım.
    void Patlat(int adet, string renk, double ox = 0, double oy = -12)
    {
        string[] renkler = { "#E9B949", "#5B8DB8", "#6A9A5B", "#E39AB0", "#C8443C", "#8A6FB0" };
        var l = new List<double[]>(); var r = new List<Rectangle>();
        for (int i = 0; i < adet && isik.Children.Count < 40; i++)
        {
            var k = Kutu(Firca(renk ?? renkler[zar.Next(renkler.Length)]), 0, 0, 3, 3);
            double a = zar.NextDouble() * Math.PI, h = (renk == null ? 130 : 55) * (0.5 + zar.NextDouble());
            l.Add(new[] { AyakX + ox * yon, AyakY + oy, Math.Cos(a) * h, -Math.Sin(a) * h }); r.Add(k); isik.Children.Add(k);
        }
        double omur = renk == null ? 0.9 : 0.35, bas = An(), son = bas;
        Action adim = null;
        adim = delegate
        {
            double an = An(), dt = an - son; son = an;
            for (int i = 0; i < r.Count; i++)
            {
                l[i][3] += 330 * dt; l[i][0] += l[i][2] * dt; l[i][1] += l[i][3] * dt;
                Canvas.SetLeft(r[i], Math.Round(l[i][0])); Canvas.SetTop(r[i], Math.Round(l[i][1]));
            }
            if (an - bas > omur || bitti) { Kare.Cikar(adim); foreach (var q in r) isik.Children.Remove(q); }
        };
        adim(); Kare.Ekle(adim);
    }

    static Brush Firca(string s) { var f = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); f.Freeze(); return f; }
    static Rectangle Kutu(Brush f, double x, double y, double w, double h) { var r = new Rectangle { Fill = f }; Koy(r, x, y, w, h); return r; }
    static void Koy(Rectangle r, double x, double y, double w, double h) { Canvas.SetLeft(r, x); Canvas.SetTop(r, y); r.Width = w; r.Height = h; }
    static double Sinirla(double v, double a, double b) { return b < a ? a : v < a ? a : v > b ? b : v; }

    // ---------- pencere ve ekran ----------

    int sonPx = -9999, sonPy = -9999;
    void Tasi()
    {
        if (hwnd == IntPtr.Zero) return;
        int px = (int)Math.Floor((x - AyakX) * olcek + 0.25), py = (int)Math.Round((y - AyakY) * olcek); // 0,25: yarım piksellik adımlar eşit aralıkla düşsün
        if (px == sonPx && py == sonPy) return;
        sonPx = px; sonPy = py;
        SetWindowPos(hwnd, IntPtr.Zero, px, py, 0, 0, 0x415); // boy, sıra, etkinlik değişmez
    }

    bool Gorunuyor()
    {
        if (widget.HepUstte || ustte || DenemeGorunur) return true;
        var p = new Smg { x = (int)(x * olcek), y = (int)((y - 14) * olcek) };
        return WindowFromPoint(p) == hwnd;
    }

    /// O noktada masaüstü mü görünüyor (üstünde başka pencere yok mu)?
    bool MasaustuMu(double px, double py)
    {
        if (widget.HepUstte || DenemeGorunur) return true;
        IntPtr h = WindowFromPoint(new Smg { x = (int)(px * olcek), y = (int)(py * olcek) });
        if (h == hwnd) return true;
        var s = new StringBuilder(64); GetClassName(h, s, 64);
        string a = s.ToString();
        return a == "SysListView32" || a == "SHELLDLL_DefView" || a == "Progman" || a == "WorkerW" || a == "SysDragImage";
    }

    Rect EkranAlani(Point? p)
    {
        if (p != null)
        {
            var m = new MONITORINFO { boy = 40 };
            if (GetMonitorInfo(MonitorFromPoint(new Smg { x = (int)p.Value.X, y = (int)p.Value.Y }, 2), ref m))
                return new Rect(m.l2 / olcek, m.t2 / olcek, (m.r2 - m.l2) / olcek, (m.b2 - m.t2) / olcek);
        }
        return SystemParameters.WorkArea;
    }

    /// Ekran düzeni değişince ana ekrana döner.
    public void EkranDegisti() { alan = EkranAlani(null); simgeAn = -99; x = Sinirla(x, alan.Left + 30, alan.Right - 30); y = Math.Min(y, alan.Bottom - 40); if (hal != Hal.Tutulu) { vx = vy = 0; Dus(); } }

    static double BosSaniye()
    {
        if (DenemeBos.HasValue) return DenemeBos.Value;
        var g = new SonGirdi { boy = 8 };
        return GetLastInputInfo(ref g) ? unchecked((uint)Environment.TickCount - g.an) / 1000.0 : 0;
    }

    internal static Point? DenemeFaresi; // yalnız denemede: gerçek fareye dokunmadan sürüklemek için
    internal static bool DenemeGorunur, DenemeTamEkran;
    internal static double? DenemeBos;
    internal static bool? DenemeTusu;
    static bool TusBasili()
    {
        if (DenemeTusu != null) return DenemeTusu.Value;
        return GetAsyncKeyState(SystemParameters.SwapButtons ? 2 : 1) < 0;
    }

    static Smg Fare()
    {
        if (DenemeFaresi != null) return new Smg { x = (int)DenemeFaresi.Value.X, y = (int)DenemeFaresi.Value.Y };
        Smg p; GetCursorPos(out p); return p;
    }

    [StructLayout(LayoutKind.Sequential)] struct Smg { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct SonGirdi { public uint boy, an; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int boy, l, t, r, b, l2, t2, r2, b2, bayrak; }
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Smg p);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref SonGirdi g);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Smg p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Smg p, int f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO m);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h, IntPtr s, int x, int y, int cx, int cy, uint f);
}

/// Atılan kartopu: tıklamayı geçiren küçücük bir pencere; yere değince dağılır.
public class Kartopu
{
    readonly Window pencere; readonly Canvas c = new Canvas();
    readonly Rectangle[] parca = new Rectangle[6];
    IntPtr hwnd; double x, y, vx, vy, taban, olcek, dagilma, son; Rect alan;
    readonly Stopwatch saat = Stopwatch.StartNew();

    public Kartopu(Widget w)
    {
        for (int i = 0; i < 6; i++) { parca[i] = new Rectangle { Fill = i % 3 == 2 ? Brushes.LightSteelBlue : Brushes.White }; c.Children.Add(parca[i]); }
        RenderOptions.SetEdgeMode(c, EdgeMode.Aliased);
        pencere = new Window { Title = "Tiktik kartopu", Width = 60, Height = 40, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            ShowActivated = false, AllowsTransparency = true, Background = Brushes.Transparent, IsHitTestVisible = false, Content = c, Left = -4000, Top = 0 };
        pencere.SourceInitialized += delegate { hwnd = new WindowInteropHelper(pencere).Handle; Widget.MasaustuneBagla(pencere, delegate { return w.HepUstte; }); };
    }

    public void At(double x0, double y0, double hx, double hy, double yer, double ol, Rect a)
    {
        x = x0; y = y0; vx = hx; vy = hy; taban = yer; olcek = ol; alan = a; dagilma = -1; son = saat.Elapsed.TotalSeconds;
        for (int i = 0; i < 6; i++) Koy(i, i == 0 ? 27 : i == 1 ? 27 : 0, i == 0 ? 17 : 18, i < 2 ? 6 : 0, i == 0 ? 6 : i == 1 ? 4 : 0);
        pencere.Show(); Yerlestir(); Kare.Ekle(Adim);
    }

    public void Kapat() { Kare.Cikar(Adim); pencere.Close(); }
    void Koy(int i, double px, double py, double w, double h) { Canvas.SetLeft(parca[i], px); Canvas.SetTop(parca[i], py); parca[i].Width = w; parca[i].Height = h; }
    void Yerlestir() { Tiktik.SetWindowPos(hwnd, IntPtr.Zero, (int)((x - 30) * olcek), (int)((y - 20) * olcek), 0, 0, 0x415); }

    void Adim()
    {
        double an = saat.Elapsed.TotalSeconds, dt = Math.Min(an - son, 0.05); son = an;
        if (dagilma >= 0)
        {
            dagilma += dt;
            for (int i = 0; i < 6; i++) { double a = Math.PI * (i + 0.5) / 6, r = 70 * dagilma; Koy(i, 29 + Math.Cos(a) * r, 26 - Math.Sin(a) * r + 160 * dagilma * dagilma, 3, 3); }
            if (dagilma > 0.35) { Kare.Cikar(Adim); pencere.Hide(); }
            return;
        }
        vy += 700 * dt; x += vx * dt; y += vy * dt;
        if (y > taban - 5 || x < alan.Left + 8 || x > alan.Right - 8) { y = Math.Min(y, taban - 8); dagilma = 0; }
        Yerlestir();
    }
}
