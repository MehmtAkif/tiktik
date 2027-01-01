// Saati gelen iş: Tiktik elindeki zili sallar, üstünde "Tamam" ve "10 dk sonra" düğmeli balon açılır. Tam ekranda susar, çıkınca söyler.
using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

public partial class Tiktik
{
    string zilBas, zilIs, zilEk, zilAnahtar;    // zilBas null ise çalan yok
    bool zilSesi;                               // bu haberin sesi çalındı
    Window zilBalonu;
    readonly DispatcherTimer zilNobet = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; // yalnız haber beklerken çalışır

    internal bool ZilVar { get { return zilBas != null; } }
    bool Caliyor { get { return hal == Hal.Hatirlat; } }

    /// anahtar çalan işleri belirtir; yeni biri eklenirse ses bir daha çalar.
    internal void ZilCal(string bas, string is_, string ek, string anahtar)
    {
        if (anahtar != zilAnahtar) zilSesi = false;
        bool degisti = bas != zilBas || is_ != zilIs || ek != zilEk;
        zilBas = bas; zilIs = is_; zilEk = ek; zilAnahtar = anahtar;
        if (degisti && zilBalonu != null) { ZilBalonKapat(); ZilBalonAc(); }
        if (!zilNobet.IsEnabled) { zilNobet.Start(); ZilNobet(); }
    }

    internal void ZilSus()
    {
        if (zilBas == null) return;
        zilBas = zilAnahtar = null;
        zilNobet.Stop();
        ZilBalonKapat();
        if (hal != Hal.Tutulu && hal != Hal.Havada) UstteYap(false);
        if (Caliyor) Basla(Hal.Dur, 2);
    }

    /// Saniyede bir: tam ekrandan çıkılmasını ve elindeki işin bitmesini bekler.
    void ZilNobet()
    {
        bool elde = hal == Hal.Tutulu || hal == Hal.Havada;
        if (Widget.TamEkranVar()) { ZilBalonKapat(); if (!elde) UstteYap(false); return; }
        if (!zilSesi) { zilSesi = true; if (widget.Ayar.odakSes && !DenemeGorunur) Zil.Cal(); }
        if (elde || ((UIElement)pencere.Content).Visibility != Visibility.Visible) return;
        UstteYap(true);
        if (Caliyor) { if (zilBalonu == null) ZilBalonAc(); return; }
        if (hal != Hal.Balon && hal != Hal.Kutla && hal != Hal.Sevil && hal != Hal.Sula && hal != Hal.ElSalla && hal != Hal.Uyan) ZileGec();
    }

    /// Odakta da masasından kalkıp haber verir; sayaç işler, düğmeye basılınca masasına döner.
    bool ZileGec()
    {
        if (zilBas == null || !yerde || Widget.TamEkranVar()) return false;
        if (x + yon * 50 < alan.Left || x + yon * 50 > alan.Right) yon = -yon;
        kapaliAn = -1; bakisAn = -9;
        UstteYap(true);
        Basla(Hal.Hatirlat, 1e9);
        balonYazi.Visibility = Visibility.Collapsed;
        ZilBalonAc();
        return true;
    }

    /// Zili bırakınca balonu kapanır, yarım kalan yazı ya da odak süresi geri gelir.
    void ZildenCik()
    {
        ZilBalonKapat();
        if (hal == Hal.Tutulu) return;
        if (yaziBitis > 0 || OdakYaz()) balonYazi.Visibility = Visibility.Visible;
    }

    void ZilPoz(double t, ref string e, ref double kolY, ref double kaydir, ref double gozX)
    {
        int s = t % 3 < 1.5 ? (int)(t / 0.3) % 2 : 0;
        e = s == 0 ? "zil1" : "zil2"; kolY = 1; kaydir = s == 0 ? 0 : -B;
        Smg f = Fare(); gozX = (f.x / olcek - x) * yon < -40 ? -1 : 1;
    }

    // ---------- balon ----------

    internal void ZilBalonKapat() { if (zilBalonu == null) return; var b = zilBalonu; zilBalonu = null; b.Close(); }

    void ZilBalonAc()
    {
        if (zilBalonu != null || zilBas == null) return;
        zilBalonu = BalonAc(zilBas, zilIs, zilEk, ZilDugme(Dil.T("Tamam", "OK"), true, widget.ZilTamam),
            ZilDugme(Dil.T("10 dk sonra", "In 10 min"), false, delegate { if (widget.ZilErtele()) Soyle(Dil.T("10 dakika sonra\nyine söylerim", "I'll tell you again\nin 10 minutes"), 3); }));
    }

    /// Başlıklı ve düğmeli balon; yeni kostüm haberi de bunu kullanır.
    Window BalonAc(string baslik, string metin, string ekYazi, params Button[] dugmeler)
    {
        var ic = new StackPanel();
        var bas = Widget.Yazi(baslik, 21, "Yazi", new Thickness(0)); bas.FontFamily = new FontFamily("Georgia"); bas.TextAlignment = TextAlignment.Center;
        var is_ = Widget.Yazi(metin, 14, "Yazi", new Thickness(0, 2, 0, 0)); is_.TextAlignment = TextAlignment.Center; is_.MaxHeight = 40; is_.TextTrimming = TextTrimming.CharacterEllipsis;
        ic.Children.Add(bas); ic.Children.Add(is_);
        if (ekYazi != null) { var ek = Widget.Yazi(ekYazi, 12, "Soluk", new Thickness(0, 2, 0, 0)); ek.TextAlignment = TextAlignment.Center; ic.Children.Add(ek); }
        var sira = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
        foreach (var d in dugmeler) sira.Children.Add(d);
        ic.Children.Add(sira);

        var kutu = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(15, 9, 15, 12), Child = ic, MaxWidth = 260, Margin = new Thickness(8) };
        kutu.SetResourceReference(Border.BackgroundProperty, "Zemin"); kutu.SetResourceReference(Border.BorderBrushProperty, "Cizgi");
        var w = new Window { Title = "Tiktik", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, AllowsTransparency = true,
            Background = Brushes.Transparent, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, Content = kutu, FontFamily = new FontFamily("Segoe UI"),
            Left = -4000, Top = 0, UseLayoutRounding = true, SnapsToDevicePixels = true };
        TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);
        AutomationProperties.SetName(w, baslik + " " + metin);
        w.SourceInitialized += delegate { Widget.OdakAlma(w); };    // düğmesine basınca yazdığın pencere arkaya düşmesin
        w.SizeChanged += delegate { ZilBalonYeri(w); };
        w.Show();
        ZilBalonYeri(w);
        return w;
    }

    Button ZilDugme(string ad, bool secili, Action is_)
    {
        var d = new Button { Content = ad, Tag = secili ? "secili" : null, Margin = new Thickness(3, 0, 3, 0), Padding = new Thickness(12, 5, 12, 6) };
        d.SetResourceReference(FrameworkElement.StyleProperty, "Cip");
        d.Click += delegate { is_(); };
        return d;
    }

    /// Başının üstünde, ekranın içinde durur. Yukarıda yer yoksa ayaklarının altına geçer.
    void ZilBalonYeri(Window w)
    {
        double bas = y - 10 * B + Math.Min(BasUstu() - 1, -5) * B - 2, ust = bas - w.ActualHeight + 4;
        w.Left = Math.Round(Sinirla(x - w.ActualWidth / 2, alan.Left, alan.Right - w.ActualWidth));
        w.Top = Math.Round(ust >= alan.Top ? ust : y);
    }
}
