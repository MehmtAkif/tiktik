// Haftalık takvim: işler gün sütunlarında durur, tutup başka güne sürüklenir.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public class Takvim
{
    readonly Widget widget;
    readonly Window pencere;
    readonly Grid kok;
    readonly Panel gunler;
    readonly Canvas ustu;
    readonly TextBlock aralik, alt;
    readonly Button onceki, sonraki, buHafta, kapat;
    readonly Border[] sutunlar = new Border[7];
    DateTime pazartesi;
    List<Yayin> yayinlar = new List<Yayin>();
    int enCokYayin;

    // sürükleme
    string basiliId; DateTime kaynakGun; Point basilan, tutus; FrameworkElement basiliKart;
    bool surukleniyor, duzenleniyor;
    Image hayalet;
    int hedef = -1;
    DispatcherTimer cevir; Button cevirDugme;

    public Takvim(Widget w, Action kapandi)
    {
        widget = w;
        pencere = (Window)Program.XamlOku("Takvim.xaml");
        kok = (Grid)pencere.FindName("Kok");
        gunler = (Panel)pencere.FindName("Gunler");
        ustu = (Canvas)pencere.FindName("Ustu");
        aralik = (TextBlock)pencere.FindName("Aralik");
        alt = (TextBlock)pencere.FindName("Alt");
        onceki = (Button)pencere.FindName("Onceki");
        sonraki = (Button)pencere.FindName("Sonraki");
        buHafta = (Button)pencere.FindName("BuHafta");

        onceki.Click += delegate { HaftaDegistir(-7); };
        sonraki.Click += delegate { HaftaDegistir(7); };
        buHafta.Click += delegate { pazartesi = HaftaBasi(Widget.Bugun()); Ciz(); };
        kapat = (Button)pencere.FindName("Kapat");
        kapat.Click += delegate { pencere.Close(); };
        ((Grid)pencere.FindName("Baslik")).MouseLeftButtonDown += delegate { try { pencere.DragMove(); } catch (InvalidOperationException) { } };

        kok.MouseMove += delegate(object s, MouseEventArgs e) { if (basiliId != null) Surukle(e.GetPosition(kok)); };
        kok.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { if (basiliId != null) Birak(true); };
        kok.LostMouseCapture += delegate { if (basiliId != null) Birak(false); };
        pencere.PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control && !duzenleniyor) { e.Handled = true; widget.GeriAl(); return; }
            if (e.Key != Key.Escape || duzenleniyor) return;
            e.Handled = true;
            if (basiliId != null) Birak(false); else pencere.Close();
        };
        // Kapanınca bellekte tutulmaz, düğmeye basılınca yeniden kurulur.
        pencere.Closed += delegate { cevir.Stop(); kapandi(); };

        cevir = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
        cevir.Tick += delegate { if (cevirDugme != null) HaftaDegistir(cevirDugme == onceki ? -7 : 7); };
    }

    /// Dil değişince de çağrılır.
    public void MetinleriKur()
    {
        Widget.IpucuVer(onceki, Dil.T("Önceki hafta", "Previous week"));
        Widget.IpucuVer(sonraki, Dil.T("Sonraki hafta", "Next week"));
        Widget.IpucuVer(kapat, Dil.T("Kapat", "Close"));
        buHafta.Content = Dil.T("Bu hafta", "This week");
        Tazele();
    }

    public bool Acik { get { return pencere.IsVisible; } }

    public void Goster()
    {
        if (Acik) { pencere.Activate(); return; }
        pazartesi = HaftaBasi(Widget.Bugun());
        Rect a = SystemParameters.WorkArea;
        pencere.Width = Math.Min(1172, a.Width);
        pencere.Height = Math.Min(560, a.Height);
        pencere.Left = a.Left + (a.Width - pencere.Width) / 2;
        pencere.Top = a.Top + (a.Height - pencere.Height) / 2;
        MetinleriKur();
        Ciz();
        pencere.Show();
        pencere.Activate();
    }

    static DateTime HaftaBasi(DateTime g) { return g.AddDays(1 - Widget.HaftaGunu(g)); }

    void HaftaDegistir(int gun) { pazartesi = pazartesi.AddDays(gun); Ciz(); }

    /// Veri dışarıdan değişince; yazarken ya da sürüklerken ekranı bozmaz.
    public void Tazele() { if (Acik && !duzenleniyor && basiliId == null) Ciz(); }

    static bool Gorunur(Gorev g, DateTime gun, DateTime bugun)
    {
        if (g.tekrar == "hergun") return false; // altta ayrı satırda
        bool bitti = g.bitenler.Contains(Widget.Anahtar(gun));
        if (gun < bugun) return bitti;
        if (g.tekrar == "haftalik") return g.gunler != null && g.gunler.Contains(Widget.HaftaGunu(gun));
        if (g.bitenler.Count > 0) return bitti;
        string a = Widget.Anahtar(gun);
        return gun == bugun ? string.CompareOrdinal(g.tarih, a) <= 0 : g.tarih == a;
    }

    void Ciz()
    {
        DateTime bugun = Widget.Bugun(), pazar = pazartesi.AddDays(6);
        aralik.Text = Dil.Aralik(pazartesi, pazar);
        buHafta.Visibility = pazartesi == HaftaBasi(bugun) ? Visibility.Collapsed : Visibility.Visible;
        yayinlar = widget.Yayinlar();
        enCokYayin = Enumerable.Range(0, 7).Max(i => Widget.GununYayinlari(yayinlar, pazartesi.AddDays(i)).Count);
        gunler.Children.Clear();
        for (int i = 0; i < 7; i++) { sutunlar[i] = Sutun(pazartesi.AddDays(i), bugun); gunler.Children.Add(sutunlar[i]); }
        AltYazi();
        if (surukleniyor) HedefGoster(-1);
    }

    void AltYazi()
    {
        var h = widget.Gorevler.Where(g => g.tekrar == "hergun").OrderBy(g => g.saat ?? "99").Select(g => g.saat == null ? g.metin : g.metin + " " + g.saat).ToList();
        h.AddRange(yayinlar.Where(y => y.gunler.Length == 7).Select(y => y.kanal + Dil.T(" yayını ", " at ") + y.saat));
        alt.Text = h.Count == 0 ? "" : Dil.T("Her gün:  ", "Every day:  ") + string.Join("  ·  ", h);
    }

    Border Sutun(DateTime gun, DateTime bugun)
    {
        bool gecmis = gun < bugun;
        var b = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1.5), BorderBrush = Brushes.Transparent,
            Background = Brushes.Transparent, Padding = new Thickness(5, 7, 5, 5), Margin = new Thickness(2, 0, 2, 0) };
        if (gun == bugun) b.SetResourceReference(Border.BackgroundProperty, "Ustunde");
        AutomationProperties.SetName(b, Dil.TamGun(gun));

        var d = new DockPanel();
        var bas = new StackPanel { Margin = new Thickness(6, 0, 0, 8) };
        bas.Children.Add(Widget.Yazi(Dil.GunAdi(gun), 12, gun == bugun ? "Yazi" : "Soluk", new Thickness(0)));
        var no = Widget.Yazi(gun.Day.ToString(), 20, gun == bugun ? "Vurgu" : gecmis ? "Biten" : "Yazi", new Thickness(0, 1, 0, 0));
        no.FontFamily = new FontFamily("Georgia");
        bas.Children.Add(no);
        // Yayın satırları: yer her sütunda aynı kalsın ki kartlar hizalı dursun
        var yy = new StackPanel { MinHeight = enCokYayin * 17, Margin = new Thickness(0, 4, 0, 0) };
        foreach (var s in Widget.GununYayinlari(yayinlar, gun))
        {
            var t = Widget.Yazi(s, 11, gecmis ? "Biten" : "Vurgu", new Thickness(0, 0, 0, 2));
            t.TextWrapping = TextWrapping.NoWrap;
            t.ToolTip = Dil.T("Yayın: ", "Out: ") + s;
            yy.Children.Add(t);
        }
        bas.Children.Add(yy);
        DockPanel.SetDock(bas, Dock.Top);
        d.Children.Add(bas);

        var liste = new StackPanel();
        foreach (var g in widget.Gorevler.Where(x => Gorunur(x, gun, bugun)).OrderBy(x => SaatBul.Gunun(x, gun) ?? "99", StringComparer.Ordinal)) liste.Children.Add(Kart(g, gun, liste));
        if (!gecmis)
        {
            var ekle = new Button { Content = Dil.T("+ Ekle", "+ Add"), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(7, 4, 7, 4), Margin = new Thickness(0, 2, 0, 0) };
            ekle.SetResourceReference(FrameworkElement.StyleProperty, "SadeDugme");
            AutomationProperties.SetName(ekle, Dil.T("Ekle: ", "Add: ") + Dil.TamGun(gun));
            ekle.Click += delegate
            {
                int yer = liste.Children.IndexOf(ekle);
                YaziKutusu(liste, yer, "", null, gun, delegate(string s, string sa) { widget.EkleGun(s, gun, sa); });
            };
            liste.Children.Add(ekle);
        }
        d.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = liste, Focusable = false });
        b.Child = d;
        return b;
    }

    FrameworkElement Kart(Gorev g, DateTime gun, StackPanel liste)
    {
        string id = g.id;
        bool bitti = g.bitenler.Contains(Widget.Anahtar(gun));
        var metin = Widget.Yazi(g.metin, 12.5, bitti ? "Biten" : "Yazi", new Thickness(0));
        if (bitti) metin.TextDecorations = TextDecorations.Strikethrough;
        var ic = new StackPanel();
        ic.Children.Add(metin);
        string not = string.Join(" · ", new[] { g.saat, g.tekrar == "haftalik" ? Dil.Her(gun.DayOfWeek) : g.not }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (!string.IsNullOrWhiteSpace(not)) ic.Children.Add(Widget.Yazi(not, 11, "Soluk", new Thickness(0, 2, 0, 0)));

        var k = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(8, 6, 6, 7), Margin = new Thickness(0, 0, 0, 5), Child = ic };
        k.SetResourceReference(Border.BackgroundProperty, "Zemin");
        k.SetResourceReference(Border.BorderBrushProperty, "Cizgi");
        AutomationProperties.SetName(k, g.metin);
        Action duzenle = delegate
        {
            var x = widget.Gorevler.FirstOrDefault(y => y.id == id);
            int yer = liste.Children.IndexOf(k);
            if (x == null || yer < 0) return;
            liste.Children.Remove(k);
            YaziKutusu(liste, yer, Widget.Birlestir(x), x.saat, gun, delegate(string s, string sa) { widget.Degistir(id, delegate(Gorev y) { Widget.Yaz(s, y, sa); SaatBul.GecmisiSustur(y, Tiktik.Simdi()); }); widget.Ciz(); });
        };
        if (!bitti)
        {
            k.Cursor = Cursors.Hand;
            k.MouseEnter += delegate { k.SetResourceReference(Border.BorderBrushProperty, "Kutu"); };
            k.MouseLeave += delegate { k.SetResourceReference(Border.BorderBrushProperty, "Cizgi"); };
            k.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (e.ClickCount == 2) { Birak(false); duzenle(); return; }
                Bas(id, gun, k, e.GetPosition(kok), e.GetPosition(k));
                kok.CaptureMouse();
            };
        }
        k.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
        {
            e.Handled = true;
            var m = new ContextMenu();
            m.Items.Add(Widget.Oge(Dil.T("Düzenle", "Edit"), duzenle));
            m.Items.Add(Widget.Oge(Dil.T("Sil", "Delete"), delegate { widget.Sil(id); alt.Text = Dil.T("Silindi: ", "Deleted: ") + g.metin + Dil.T(". Geri almak için Ctrl+Z.", ". Press Ctrl+Z to undo."); }));
            Widget.Ac(m, null);
        };
        return k;
    }

    void YaziKutusu(StackPanel liste, int yer, string ilk, string ilkSaat, DateTime gun, Action<string, string> kaydet)
    {
        duzenleniyor = true;
        var t = new TextBox { Text = ilk, MaxLength = 200, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(FrameworkElement.StyleProperty, "SadeKutu");
        t.FontSize = 12.5;
        AutomationProperties.SetName(t, Dil.T("İşi yaz", "Write the task"));
        SaatSatiri saat = null;
        Action bak = delegate { saat.Guncelle(gun == Widget.Bugun()); };
        saat = new SaatSatiri(t, ilkSaat, bak, true) { Margin = new Thickness(0, 5, 0, 0) };
        t.TextChanged += delegate { bak(); };
        bak();
        var ic = new StackPanel(); ic.Children.Add(t); ic.Children.Add(saat);
        var k = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(6, 6, 6, 7), Margin = new Thickness(0, 0, 0, 5), Child = ic };
        k.SetResourceReference(Border.BackgroundProperty, "Zemin");
        k.SetResourceReference(Border.BorderBrushProperty, "Vurgu");
        liste.Children.Insert(yer, k);
        bool tamam = false;
        Action<bool> bitir = delegate(bool yaz)
        {
            if (tamam) return;
            tamam = true;
            duzenleniyor = false;
            if (yaz && t.Text.Trim().Length > 0 && (t.Text != ilk || saat.Saat != (ilkSaat ?? ""))) kaydet(saat.Metin, saat.Saat);
            Ciz();
        };
        t.PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { e.Handled = true; bitir(true); }
            else if (e.Key == Key.Escape) { e.Handled = true; bitir(false); }
        };
        t.LostKeyboardFocus += delegate { bitir(true); };
        pencere.Dispatcher.BeginInvoke((Action)delegate { t.Focus(); t.CaretIndex = t.Text.Length; });
    }

    // ---------- sürükleme ----------

    void Bas(string id, DateTime gun, FrameworkElement kart, Point p, Point kartta)
    {
        basiliId = id; kaynakGun = gun; basiliKart = kart; basilan = p; tutus = kartta;
        surukleniyor = false; hedef = -1;
    }

    void Surukle(Point p)
    {
        if (!surukleniyor)
        {
            if ((p - basilan).Length < 5) return;
            surukleniyor = true;
            hayalet = new Image { Source = Resim(basiliKart), Width = basiliKart.ActualWidth, Height = basiliKart.ActualHeight, Opacity = 0.92,
                RenderTransform = new RotateTransform(1.5) };
            ustu.Children.Add(hayalet);
            basiliKart.Opacity = 0.3;
            kok.Cursor = Cursors.SizeAll;
        }
        Canvas.SetLeft(hayalet, p.X - tutus.X);
        Canvas.SetTop(hayalet, p.Y - tutus.Y);

        // Okların üstünde beklenirse hafta değişir
        Button ok = Icinde(onceki, p) ? onceki : Icinde(sonraki, p) ? sonraki : null;
        if (ok != cevirDugme) { cevirDugme = ok; cevir.Stop(); if (ok != null) cevir.Start(); }

        int h = -1;
        for (int i = 0; i < 7; i++)
            if (Icinde(sutunlar[i], p) && pazartesi.AddDays(i) >= Widget.Bugun()) h = i;
        if (h != hedef) HedefGoster(h);
    }

    bool Icinde(FrameworkElement e, Point p)
    {
        if (e.ActualWidth == 0) return false;
        return e.TransformToAncestor(kok).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight)).Contains(p);
    }

    void HedefGoster(int h)
    {
        hedef = h;
        for (int i = 0; i < 7; i++)
        {
            if (i == h) sutunlar[i].SetResourceReference(Border.BorderBrushProperty, "Vurgu");
            else sutunlar[i].BorderBrush = Brushes.Transparent;
        }
    }

    void Birak(bool uygula)
    {
        string id = basiliId; bool tasindi = surukleniyor; int h = hedef;
        DateTime gun = h >= 0 ? pazartesi.AddDays(h) : kaynakGun;
        basiliId = null; surukleniyor = false; hedef = -1;
        cevir.Stop(); cevirDugme = null;
        ustu.Children.Clear(); hayalet = null;
        kok.Cursor = null;
        if (kok.IsMouseCaptured) kok.ReleaseMouseCapture();
        if (!tasindi) return;
        string mesaj = null;
        if (uygula && h >= 0 && gun != kaynakGun) mesaj = widget.Tasi(id, kaynakGun, gun);
        Ciz();
        if (mesaj != null) alt.Text = mesaj;
    }

    static ImageSource Resim(FrameworkElement e)
    {
        var v = new DrawingVisual();
        using (var c = v.RenderOpen()) c.DrawRectangle(new VisualBrush(e), null, new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        var r = new RenderTargetBitmap((int)Math.Ceiling(e.ActualWidth), (int)Math.Ceiling(e.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        r.Render(v);
        return r;
    }
}
