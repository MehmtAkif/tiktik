// Ayarlar penceresi ve ilk açılıştaki tanıtım.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

/// İki pencerenin ortak çerçevesi: başlık, kapatma düğmesi, altında içerik.
public abstract class Pencerecik
{
    protected readonly Widget widget;
    protected readonly Window pencere;
    protected readonly StackPanel icerik;
    protected readonly TextBlock ad;
    readonly Button kapat;

    protected Pencerecik(Widget w, Action kapandi)
    {
        widget = w;
        pencere = (Window)Program.XamlOku("Ayarlar.xaml");
        pencere.MaxHeight = SystemParameters.WorkArea.Height;
        icerik = (StackPanel)pencere.FindName("Icerik");
        ad = (TextBlock)pencere.FindName("Ad");
        kapat = (Button)pencere.FindName("Kapat");
        kapat.Click += delegate { pencere.Close(); };
        ((Grid)pencere.FindName("Baslik")).MouseLeftButtonDown += delegate { try { pencere.DragMove(); } catch (InvalidOperationException) { } };
        pencere.PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; if (!Esc()) pencere.Close(); } };
        pencere.Closed += delegate { kapandi(); };
    }

    public void Goster()
    {
        if (!pencere.IsVisible) { Ciz(); pencere.Show(); }
        pencere.Activate();
    }

    /// Dil değişince de çağrılır.
    public void Ciz()
    {
        string s = Dil.T("Kapat", "Close");
        kapat.ToolTip = s; AutomationProperties.SetName(kapat, s);
        icerik.Children.Clear();
        Doldur();
    }

    protected abstract void Doldur();
    protected virtual bool Esc() { return false; }   // Esc'i pencere kendisi kullandıysa true

    // ---------- ortak parçalar ----------

    protected static CheckBox Anahtar(string metin, string aciklama, bool acik, Action<bool> degisti)
    {
        var ic = new StackPanel();
        ic.Children.Add(Widget.Yazi(metin, 13.5, "Yazi", new Thickness(0)));
        if (aciklama != null) ic.Children.Add(Widget.Yazi(aciklama, 12, "Soluk", new Thickness(0, 1, 0, 0)));
        var k = new CheckBox { IsChecked = acik, Content = ic };
        k.SetResourceReference(FrameworkElement.StyleProperty, "Anahtar");
        AutomationProperties.SetName(k, metin);
        k.Checked += delegate { degisti(true); };
        k.Unchecked += delegate { degisti(false); };
        return k;
    }

    /// Yan yana seçenekler; değer ve görünen ad sırayla verilir.
    protected static FrameworkElement Secenekler(string metin, string secili, Action<string> degisti, params string[] degerAd)
    {
        var sira = new StackPanel { Orientation = Orientation.Horizontal };
        string grup = Guid.NewGuid().ToString();
        for (int i = 0; i < degerAd.Length; i += 2)
        {
            string deger = degerAd[i];
            var r = new RadioButton { Content = degerAd[i + 1], GroupName = grup, IsChecked = deger == secili };
            r.SetResourceReference(FrameworkElement.StyleProperty, "Secenek");
            AutomationProperties.SetName(r, metin + ": " + degerAd[i + 1]);
            r.Checked += delegate { degisti(deger); };
            sira.Children.Add(r);
        }
        var cerceve = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(2), Child = sira, HorizontalAlignment = HorizontalAlignment.Right };
        cerceve.SetResourceReference(Border.BackgroundProperty, "Ustunde");
        var satir = new DockPanel { Margin = new Thickness(8, 5, 8, 5), LastChildFill = false };
        var t = Widget.Yazi(metin, 13.5, "Yazi", new Thickness(0));
        t.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(cerceve, Dock.Right);
        satir.Children.Add(cerceve); satir.Children.Add(t);
        return satir;
    }

    protected static Button Dugme(string metin, string bicim, Action is_)
    {
        var b = new Button { Content = metin };
        b.SetResourceReference(FrameworkElement.StyleProperty, bicim);
        b.Click += delegate { is_(); };
        return b;
    }

    protected FrameworkElement DilSecenegi()
    {
        return Secenekler(Dil.T("Dil", "Language"), widget.Ayar.dil, delegate(string d) { widget.Ayar.dil = d; widget.DilDegisti(); },
            "windows", Dil.T("Windows ile aynı", "Same as Windows"), "tr", "Türkçe", "en", "English");
    }

    /// Adının yazıldığı kutu. Yazdıkça geçer; boş bırakılırsa Tiktik olur.
    protected FrameworkElement AdKutusu(string metin, Action sonra)
    {
        var k = new TextBox { Text = widget.Adi, MaxLength = Widget.AdBoyu };
        k.SetResourceReference(FrameworkElement.StyleProperty, "SadeKutu");
        AutomationProperties.SetName(k, metin);
        var cerceve = new Border { Width = 170, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(11, 6, 11, 7), Child = k, Cursor = Cursors.IBeam, Background = Brushes.Transparent };
        cerceve.SetResourceReference(Border.BorderBrushProperty, "Kutu");
        cerceve.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (!k.IsKeyboardFocused) { e.Handled = true; k.Focus(); } };
        k.GotKeyboardFocus += delegate { cerceve.SetResourceReference(Border.BorderBrushProperty, "Vurgu"); k.SelectAll(); };
        k.LostKeyboardFocus += delegate { cerceve.SetResourceReference(Border.BorderBrushProperty, "Kutu"); k.Text = widget.Adi; };
        k.TextChanged += delegate { if (k.Text == widget.Adi) return; widget.AdVer(k.Text); sonra(); };
        var satir = new DockPanel { Margin = new Thickness(8, 5, 8, 5), LastChildFill = false };
        var t = Widget.Yazi(metin, 13.5, "Yazi", new Thickness(0));
        t.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(cerceve, Dock.Right);
        satir.Children.Add(cerceve); satir.Children.Add(t);
        return satir;
    }

    /// Yan yana renk yuvarlakları; seçilen renk hemen Tiktik'e geçer.
    protected FrameworkElement TiktikRengi(string metin, Action sonra)
    {
        var a = widget.Ayar;
        var sira = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, -5, 0) };
        string grup = Guid.NewGuid().ToString();
        foreach (var r in Karakter.Renkler)
        {
            string anahtar = r[0], renkAdi = Dil.T(r[2], r[3]);
            var d = new RadioButton { GroupName = grup, IsChecked = Karakter.Secili(a) == r, ToolTip = renkAdi,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(r[1])) };
            d.SetResourceReference(FrameworkElement.StyleProperty, "RenkSec");
            AutomationProperties.SetName(d, metin + ": " + renkAdi);
            d.Checked += delegate { a.tiktikRengi = anahtar; widget.TiktikGorunusu(); if (sonra != null) sonra(); };
            sira.Children.Add(d);
        }
        var satir = new DockPanel { Margin = new Thickness(8, 5, 8, 5), LastChildFill = false };
        var t = Widget.Yazi(metin, 13.5, "Yazi", new Thickness(0));
        t.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(sira, Dock.Right);
        satir.Children.Add(sira); satir.Children.Add(t);
        return satir;
    }

    protected CheckBox AcilisAnahtari()
    {
        return Anahtar(Dil.T("Bilgisayar açılınca başlasın", "Start when the computer starts"), null, Widget.AcilistaBaslar, widget.AcilisAyarla);
    }

    protected CheckBox GezmeAnahtari(string metin)
    {
        return Anahtar(metin, Dil.T("Kapalıyken durduğu yerde kalır.", "When off, it stays where it is."),
            widget.Ayar.dolassin, delegate(bool a) { widget.Ayar.dolassin = a; widget.AyarKaydet(); });
    }

    protected CheckBox DansAnahtari()
    {
        return Anahtar(Dil.T("Müzikte dans etsin", "Dance to music"), Dil.T("Spotify gibi müzik programlarında. Ses kaydedilmez.", "With music apps such as Spotify. Nothing is recorded."),
            widget.Ayar.dans, delegate(bool a) { widget.Ayar.dans = a; widget.AyarKaydet(); });
    }
}

public class AyarPenceresi : Pencerecik
{
    FrameworkElement renkSatiri;

    public AyarPenceresi(Widget w, Action kapandi) : base(w, kapandi) { }

    protected override void Doldur()
    {
        var a = widget.Ayar;
        ad.Text = Dil.T("Ayarlar", "Settings");
        icerik.Children.Add(DilSecenegi());
        icerik.Children.Add(Secenekler(Dil.T("Tema", "Theme"), a.gorunum, delegate(string d) { a.gorunum = d; widget.AyarKaydet(); widget.RenkleriKur(); },
            "windows", Dil.T("Windows ile aynı", "Same as Windows"), "acik", Dil.T("Açık", "Light"), "koyu", Dil.T("Koyu", "Dark")));
        icerik.Children.Add(AcilisAnahtari());
        icerik.Children.Add(Anahtar(Dil.T("Hep üstte dursun", "Always on top"), Dil.T("Kapalıyken pencerelerin arkasında kalır.", "When off, it stays behind other windows."),
            a.ustte, delegate(bool x) { a.ustte = x; widget.AyarKaydet(); widget.KatmanKur(); }));
        var dolu = Widget.Yazi(Dil.T("Bu kısayolu başka bir program kullanıyor, öbürünü seç.", "Another program uses this shortcut, pick the other one."), 12, "Vurgu", new Thickness(8, 0, 8, 4));
        Action doluBak = delegate { dolu.Visibility = widget.KisayolDolu ? Visibility.Visible : Visibility.Collapsed; };
        icerik.Children.Add(Secenekler(Dil.T("Hızlı iş ekle", "Quick add"), a.kisayol, delegate(string d) { a.kisayol = d; widget.AyarKaydet(); widget.KisayolKur(); doluBak(); },
            "bosluk", Dil.T("Ctrl+Shift+Boşluk", "Ctrl+Shift+Space"), "t", "Alt+Shift+T", "yok", Dil.T("Kapalı", "Off")));
        icerik.Children.Add(dolu); doluBak();
        var adi = Widget.Yazi(widget.Adi, 12, "Soluk", new Thickness(8, 12, 8, 3));
        icerik.Children.Add(adi);
        icerik.Children.Add(AdKutusu(Dil.T("Adı", "Name"), delegate { adi.Text = widget.Adi; }));
        if (Karakter.EskiVar)
            icerik.Children.Add(Secenekler(Dil.T("Görünüş", "Look"), Karakter.Kulakli(a) ? "kulakli" : "eski", delegate(string d)
            {
                a.karakter = d; widget.TiktikGorunusu();
                renkSatiri.Visibility = d == "kulakli" ? Visibility.Visible : Visibility.Collapsed;
            }, "eski", Dil.T("Eski", "Classic"), "kulakli", Dil.T("Kulaklı", "With ears")));
        renkSatiri = TiktikRengi(Dil.T("Rengi", "Color"), null);
        renkSatiri.Visibility = Karakter.Kulakli(a) ? Visibility.Visible : Visibility.Collapsed;
        icerik.Children.Add(renkSatiri);
        icerik.Children.Add(GezmeAnahtari(Dil.T("Gezsin", "Wander around")));
        icerik.Children.Add(DansAnahtari());
        icerik.Children.Add(Anahtar(Dil.T("Hatırlatma yapsın", "Give reminders"),
            Dil.T("Bir saat aralıksız oturunca esnemeyi, listende “su iç” varsa suyu.", "To stretch after an hour of sitting, and to drink water if “drink water” is on your list."),
            a.hatirlat, delegate(bool x) { a.hatirlat = x; widget.AyarKaydet(); }));

        icerik.Children.Add(Widget.Yazi(Dil.T("Ses", "Sound"), 12, "Soluk", new Thickness(8, 12, 8, 3)));
        icerik.Children.Add(Anahtar(Dil.T("Ses çalsın", "Play a sound"), Dil.T("Odak süresi bitince ve bir işin saati gelince.", "When focus time is up and when a task is due."), a.odakSes, delegate(bool x) { a.odakSes = x; widget.AyarKaydet(); }));

        var alt = new StackPanel { Orientation = Orientation.Horizontal };
        var t = Dugme(Dil.T("Tanıtımı göster", "Show the intro"), "SadeDugme", delegate { pencere.Close(); widget.TanitimAc(); });
        var k = Dugme(Dil.T("Listenin klasörünü aç", "Open the list folder"), "SadeDugme", delegate { try { Process.Start("explorer.exe", "\"" + widget.Klasor.TrimEnd('\\') + "\""); } catch { } });
        t.Padding = k.Padding = new Thickness(8, 5, 8, 5);
        alt.Children.Add(t); alt.Children.Add(k);
        var surum = Widget.Yazi("Tiktik " + Surum.Yazi, 12, "Soluk", new Thickness(0, 0, 8, 0));
        surum.VerticalAlignment = VerticalAlignment.Center;
        var satir = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false };
        DockPanel.SetDock(surum, Dock.Right);
        satir.Children.Add(surum); satir.Children.Add(alt);
        icerik.Children.Add(satir);
    }
}

/// Kıyafetler Tiktik'in üstünde görünür, tıklanan hemen giyilir.
public class Gardirop : Pencerecik
{
    public Gardirop(Widget w, Action kapandi) : base(w, kapandi) { }

    protected override void Doldur()
    {
        var a = widget.Ayar;
        ad.Text = Dil.T("Gardırop", "Wardrobe");
        var raf = new WrapPanel { Width = 410, HorizontalAlignment = HorizontalAlignment.Center };
        string grup = Guid.NewGuid().ToString();
        Ekle(raf, grup, "", Dil.T("Sürpriz", "Surprise"), Dil.T("Her gün başka bir kıyafet", "A different outfit every day"));
        Ekle(raf, grup, "yok", null, null);
        foreach (var k in Kiyafet.Hepsi.Where(x => x.Bitki == 0)) Ekle(raf, grup, k.Ad, null, null);
        icerik.Children.Add(raf);
        BahceRafi(grup);
    }

    /// Bahçeyle açılan kostümler: açılanlar seçilir, gelecekler gölge durur.
    void BahceRafi(string grup)
    {
        int n = widget.Bahcesi.Sayi();
        var hepsi = Kiyafet.Hepsi.Where(k => k.Bitki > 0).ToList();
        var sirada = hepsi.FirstOrDefault(k => !widget.KostumAcik(k));
        var cizgi = new Border { Height = 1, Margin = new Thickness(8, 8, 8, 0) }; cizgi.SetResourceReference(Border.BackgroundProperty, "Cizgi");
        icerik.Children.Add(cizgi);

        var bas = new DockPanel { Margin = new Thickness(8, 11, 8, 0) };
        var sayi = Widget.Yazi(n + Dil.T(" bitki", n == 1 ? " plant" : " plants"), 12.5, "Soluk", new Thickness(0)); sayi.VerticalAlignment = VerticalAlignment.Bottom;
        DockPanel.SetDock(sayi, Dock.Right);
        bas.Children.Add(sayi); bas.Children.Add(Widget.Yazi(Dil.T("Bahçenden", "From your garden"), 14.5, "Yazi", new Thickness(0)));
        icerik.Children.Add(bas);

        string aciklama = Dil.T("Hepsi açıldı, bahçen çok güzel oldu.", "All unlocked. Your garden looks lovely.");
        if (sirada != null)
        {
            int once = hepsi.Where(k => k.Bitki < sirada.Bitki).Select(k => k.Bitki).DefaultIfEmpty(0).Last(), kalan = sirada.Bitki - n;
            double oran = Math.Max(0, Math.Min(1, (double)(n - once) / (sirada.Bitki - once)));
            var dolu = new Border { CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Color.FromRgb(0x6A, 0x9A, 0x5B)) };
            var cubuk = new Grid();
            cubuk.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(oran, GridUnitType.Star) });
            cubuk.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - oran, GridUnitType.Star) });
            cubuk.Children.Add(dolu);
            var yol = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(8, 8, 8, 0), Child = cubuk };
            yol.SetResourceReference(Border.BackgroundProperty, "Ustunde");
            icerik.Children.Add(yol);
            aciklama = Dil.T(kalan + " bitki sonra " + sirada.Gorunen + ". İş bitirdiğin her gün bir bitki çıkar.",
                sirada.Gorunen + " in " + kalan + (kalan == 1 ? " plant" : " plants") + ". Every day you finish a task grows one.");
        }
        icerik.Children.Add(Widget.Yazi(aciklama, 12, "Soluk", new Thickness(8, 6, 8, 6)));

        var raf = new WrapPanel { Width = 410, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var k in hepsi) if (widget.KostumAcik(k)) Ekle(raf, grup, k.Ad, null, null); else raf.Children.Add(Kapali(k));
        icerik.Children.Add(raf);
    }

    FrameworkElement Kapali(Kiyafet k)
    {
        string yazi = k.Bitki + Dil.T(" bitki", " plants");
        var b = new Border { Width = 82, Height = 102, Padding = new Thickness(3, 6, 3, 6), Background = Brushes.Transparent, Child = Kutucuk(Tiktik.Golge(widget.Ayar, k), yazi),
            ToolTip = Dil.T("Bahçende " + k.Bitki + " bitki olunca açılır", "Opens when your garden has " + k.Bitki + " plants") };
        AutomationProperties.SetName(b, yazi);
        return b;
    }

    /// Kostümün resmi ve altındaki yazı.
    static StackPanel Kutucuk(Canvas t, string yazi)
    {
        var c = new Canvas { Width = 48, Height = 50 };
        RenderOptions.SetEdgeMode(c, EdgeMode.Aliased);
        t.RenderTransform = new ScaleTransform(3, 3); Canvas.SetTop(t, 19);
        c.Children.Add(t);
        var y = Widget.Yazi(yazi, 11, "Soluk", new Thickness(0, 5, 0, 0));
        y.TextAlignment = TextAlignment.Center;
        // beyaz şapkalar açık temada, koyular koyu temada kaybolmasın diye orta ton zemin
        var zemin = new Border { Background = new SolidColorBrush(Color.FromRgb(0x33, 0x47, 0x5B)), CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 3, 11, 5), HorizontalAlignment = HorizontalAlignment.Center, Child = c };
        var ic = new StackPanel(); ic.Children.Add(zemin); ic.Children.Add(y);
        return ic;
    }

    void Ekle(Panel raf, string grup, string deger, string yazi, string ipucu)
    {
        var a = widget.Ayar;
        var k = Kiyafet.Giyilen(new Ayar { kiyafet = deger }, Widget.Bugun(), widget.Bahcesi);
        if (yazi == null) yazi = k.Gorunen;
        var d = new RadioButton { GroupName = grup, Content = Kutucuk(Tiktik.Resim(a, k, "", 4, 4), yazi), IsChecked = (a.kiyafet ?? "") == deger, ToolTip = ipucu };
        d.SetResourceReference(FrameworkElement.StyleProperty, "KiyafetSec");
        AutomationProperties.SetName(d, yazi);
        d.Checked += delegate { a.kiyafet = deger; widget.TiktikGorunusu(); };
        raf.Children.Add(d);
    }
}

public class Tanitim : Pencerecik
{
    const int SayfaSayisi = 4;
    Action sahne; // üstteki resmi yeniden çizer
    int sayfa;

    public Tanitim(Widget w, Action kapandi) : base(w, kapandi)
    {
        pencere.PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Right && sayfa < SayfaSayisi - 1 && !OklarOnun) { e.Handled = true; Git(1); }
            else if (e.Key == Key.Left && sayfa > 0 && !OklarOnun) { e.Handled = true; Git(-1); }
        };
    }

    static bool OklarOnun { get { return Keyboard.FocusedElement is RadioButton || Keyboard.FocusedElement is TextBox; } }
    void Git(int yon) { sayfa += yon; Ciz(); }

    protected override void Doldur()
    {
        var s = new StackPanel { Height = 172, Margin = new Thickness(8, 14, 8, 0) }; // boy sabit: sayfa değişince pencere oynamasın
        if (sayfa == 0)
        {
            Action selam = delegate { ad.Text = Dil.T("Merhaba, ben ", "Hi, I'm ") + widget.Adi; };
            selam();
            Sahne("", 4, 0, null);
            s.Children.Add(Metin(Dil.T("Masaüstünde yaşarım, yapılacaklarını da ben tutarım.", "I live on your desktop and keep your to-do list.")));
            var n = AdKutusu(Dil.T("Adım ne olsun?", "What should my name be?"), selam); n.Margin = new Thickness(0, 12, 0, 0);
            s.Children.Add(n);
            var d = DilSecenegi(); d.Margin = new Thickness(0, 8, 0, 0);
            s.Children.Add(d);
            if (Karakter.Kulakli(widget.Ayar)) { var r = TiktikRengi(Dil.T("Rengim", "My color"), delegate { sahne(); }); r.Margin = new Thickness(0, 8, 0, 0); s.Children.Add(r); }
        }
        else if (sayfa == 1)
        {
            ad.Text = Dil.T("İşini yaz, bitince tik at", "Write it down, tick it off");
            Sahne("sevinc", 1, 1, null);
            s.Children.Add(Satir(Dil.T("Eklemek için", "To add"), Dil.T("panelin altındaki kutuya yaz, Enter'a bas.", "type under the list, press Enter.")));
            s.Children.Add(Satir(Dil.T("Başka gün, rutin", "Other days"), Dil.T("yazarken altta çıkan düğmelerden seç.", "pick a day or a routine as you type.")));
            s.Children.Add(Satir(Dil.T("Saat için", "For a time"), Dil.T("“Saat ekle”ye bas ya da yaz: Ders çalış 18:00", "press Add a time, or type it: Call mom 18:00")));
            s.Children.Add(Satir(Dil.T("Not için", "For a note"), Dil.T("sonuna # koy: Ödevi bitir #Matematik", "end with a #: Finish homework #Math")));
            s.Children.Add(Satir(Dil.T("Bütün hafta için", "Whole week"), Dil.T("takvimi aç, işleri günler arasında sürükle.", "drag tasks between days in the calendar.")));
        }
        else if (sayfa == 2)
        {
            ad.Text = Dil.T("Bana dokunabilirsin", "You can play with me");
            Sahne("", 1, 1, new[] { ".K.K.", "KKKKK", "KKKKK", ".KKK.", "..K.." });
            s.Children.Add(Satir(Dil.T("Tek tık", "Click"), Dil.T("listeyi açar ya da küçültür.", "opens or closes the list.")));
            s.Children.Add(Satir(Dil.T("Çift tık", "Double-click"), Dil.T("beni sevindirir.", "makes me happy.")));
            s.Children.Add(Satir(Dil.T("Tut ve savur", "Grab and throw"), Dil.T("uçar, bir yere inerim. Klasörlerinin üstüne de otururum.", "sends me flying. I like sitting on your folders too.")));
            s.Children.Add(Satir(Dil.T("Sağ tık", "Right-click"), Dil.T("takvimi ve ayarları açar.", "opens the calendar and settings.")));
        }
        else
        {
            ad.Text = Dil.T("Son birkaç seçim", "A few last choices");
            Sahne("kulaklik", 6, 6, null);
            s.Margin = new Thickness(0, 14, 0, 0);
            s.Children.Add(AcilisAnahtari()); s.Children.Add(GezmeAnahtari(Dil.T("Masaüstünde gezeyim", "Let me wander"))); s.Children.Add(DansAnahtari());
        }
        icerik.Children.Add(s);

        var alt = new Grid { Margin = new Thickness(8, 14, 8, 2) };
        var noktalar = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < SayfaSayisi; i++)
        {
            var n = new Ellipse { Width = 7, Height = 7, Margin = new Thickness(0, 0, 7, 0) };
            n.SetResourceReference(Shape.FillProperty, i == sayfa ? "Vurgu" : "Kutu");
            noktalar.Children.Add(n);
        }
        AutomationProperties.SetName(noktalar, Dil.T("Sayfa ", "Page ") + (sayfa + 1) + "/" + SayfaSayisi);
        alt.Children.Add(noktalar);
        var sag = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (sayfa > 0)
        {
            var g = Dugme(Dil.T("Geri", "Back"), "SadeDugme", delegate { Git(-1); });
            g.FontSize = 13.5; g.Padding = new Thickness(14, 7, 14, 7); g.Margin = new Thickness(0, 0, 6, 0);
            sag.Children.Add(g);
        }
        var ileri = sayfa < SayfaSayisi - 1 ? Dugme(Dil.T("İleri", "Next"), "AnaDugme", delegate { Git(1); }) : Dugme(Dil.T("Başla", "Start"), "AnaDugme", delegate { pencere.Close(); });
        ileri.IsDefault = true; ileri.Margin = new Thickness(0, 0, -3, 0); // odak çerçevesinin payı
        sag.Children.Add(ileri);
        alt.Children.Add(sag);
        icerik.Children.Add(alt);
    }

    static TextBlock Metin(string s) { var t = Widget.Yazi(s, 14, "Yazi", new Thickness(0)); t.LineHeight = 21; return t; }

    static Grid Satir(string bas, string metin)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 7) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(118) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        var a = Widget.Yazi(bas, 13.5, "Yazi", new Thickness(0, 0, 8, 0)); a.FontWeight = FontWeights.SemiBold;
        var b = Widget.Yazi(metin, 13.5, "Yazi", new Thickness(0));
        Grid.SetColumn(b, 1);
        g.Children.Add(a); g.Children.Add(b);
        return g;
    }

    /// Üstteki resim: yerde duran Tiktik, istenirse iki yanında küçük bir şekil.
    void Sahne(string esya, double solKolY, double sagKolY, string[] yaninda)
    {
        var c = new Canvas { Width = 400, Height = 132, ClipToBounds = true };
        RenderOptions.SetEdgeMode(c, EdgeMode.Aliased);
        sahne = delegate { c.Children.Clear(); SahneCiz(c, esya, solKolY, sagKolY, yaninda); };
        sahne();
        var b = new Border { CornerRadius = new CornerRadius(10), Child = c, Margin = new Thickness(8, 0, 8, 0) };
        b.SetResourceReference(Border.BackgroundProperty, "Ustunde");
        icerik.Children.Add(b);
    }

    void SahneCiz(Canvas c, string esya, double solKolY, double sagKolY, string[] yaninda)
    {
        Koy(c, Tiktik.Resim(widget.Ayar, Kiyafet.Giyilen(widget.Ayar, Widget.Bugun(), widget.Bahcesi), esya, solKolY, sagKolY), 200 - 8 * 6, 116 - 10 * 6, 6);
        if (yaninda != null)
        {
            foreach (var p in new[] { new[] { 96, 44, 3 }, new[] { 286, 30, 4 }, new[] { 322, 72, 3 } })
            {
                var k = new Canvas(); Kiyafet.Ekle(k, 0, 0, yaninda);
                Koy(c, k, p[0], p[1], p[2]);
            }
        }
    }

    static void Koy(Canvas c, Canvas ne, double x, double y, double olcek)
    {
        ne.RenderTransform = new ScaleTransform(olcek, olcek);
        Canvas.SetLeft(ne, x); Canvas.SetTop(ne, y);
        c.Children.Add(ne);
    }
}
