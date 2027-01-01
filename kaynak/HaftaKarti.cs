// Haftanın kartpostalı: pazar 20:00'de Tiktik zarfla bekler, tıklanınca kart açılır. İçinde olunan haftanınki ("Haftam") listeden ve menüden her an açılır.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

public class HaftaKarti
{
    const int B = 3, En = 450, Boy = 384, Kenar = 16;
    static readonly FontFamily El = new FontFamily("Segoe Print, Comic Sans MS, Segoe UI"), Duz = new FontFamily("Segoe UI");
    static readonly string[] EnIyi = { "pazartesiydi", "salıydı", "çarşambaydı", "perşembeydi", "cumaydı", "cumartesiydi", "pazardı" };

    readonly Widget widget;
    readonly Bahce bahce;
    DateTime pazartesi;
    readonly Window pencere;
    readonly Canvas kart = new Canvas { Width = En, Height = Boy, ClipToBounds = true }, ustu = new Canvas { Width = En, Height = Boy }; // düğmeler ayrı: kaydedilen resme girmez
    Button kaydet;

    /// Şu an gösterilecek kartın pazartesisi: pazar 20:00'den sonra bu hafta, öncesinde geçen hafta.
    internal static DateTime Hafta(DateTime simdi)
    {
        var p = simdi.Date.AddDays(1 - Widget.HaftaGunu(simdi));
        return simdi.DayOfWeek == DayOfWeek.Sunday && simdi.Hour >= 20 ? p : p.AddDays(-7);
    }

    static List<Bahce.Gun> Gunler(Bahce b, DateTime pazartesi) { return Enumerable.Range(0, 7).Select(i => b.Al(pazartesi.AddDays(i))).ToList(); }

    /// Hiç iş bitmeyen haftanın kartı gelmez.
    internal static bool Var(Bahce b, DateTime pazartesi) { return Gunler(b, pazartesi).Any(g => g != null && g.Biten > 0); }

    public HaftaKarti(Widget w, Bahce b, Action kapandi)
    {
        widget = w; bahce = b;
        var kagit = new Border { Background = Firca("#F6F0E1"), Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.25 } };
        var kok = new Grid { Margin = new Thickness(Kenar) };
        kok.Children.Add(kagit); kok.Children.Add(kart); kok.Children.Add(ustu);
        pencere = new Window { Title = "Tiktik", Width = En + 2 * Kenar, Height = Boy + 2 * Kenar, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            AllowsTransparency = true, Background = Brushes.Transparent, WindowStartupLocation = WindowStartupLocation.CenterScreen, UseLayoutRounding = true, Content = kok };
        TextOptions.SetTextFormattingMode(pencere, TextFormattingMode.Display);
        kok.MouseLeftButtonDown += delegate { try { pencere.DragMove(); } catch (InvalidOperationException) { } };
        pencere.PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; pencere.Close(); } };
        pencere.Closed += delegate { kapandi(); };
    }

    public void Goster(DateTime hafta)
    {
        pazartesi = hafta; Ciz();
        if (!pencere.IsVisible) pencere.Show();
        pencere.Activate();
    }

    /// Açıkken bir iş bitince ve dil değişince de çağrılır.
    public void Ciz()
    {
        kart.Children.Clear(); ustu.Children.Clear();
        DateTime pazar = pazartesi.AddDays(6), bugun = Widget.Bugun();
        var g = Gunler(bahce, pazartesi);
        string murekkep = "#2E3A55", soluk = "#6B6455";

        kart.Children.Add(new Rectangle { Width = En, Height = Boy, Fill = Firca("#F6F0E1") });
        for (int i = 0; i * 24 < En; i++) foreach (int y in new[] { 0, Boy - 7 }) // uçak postası kenarı
            kart.Children.Add(new Polygon { Fill = Firca(i % 2 == 1 ? "#C8443C" : "#5B8DB8"), Points = new PointCollection { new Point(i * 24 + 4, y), new Point(i * 24 + 14, y), new Point(i * 24 + 10, y + 7), new Point(i * 24, y + 7) } });

        // Manzara ve Tiktik
        var resim = new Image { Source = BahceResmi.Hafta(bahce, pazartesi), Width = BahceResmi.HW * B, Height = BahceResmi.HH * B, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.NearestNeighbor);
        Koy(kart, new Rectangle { Width = resim.Width + 2, Height = resim.Height + 2, Fill = Firca("#CFC6AF") }, 23, 23);
        Koy(kart, resim, 24, 24);
        var sahne = new Canvas { Width = resim.Width, Height = resim.Height, ClipToBounds = true };
        Tiktik(sahne, 121 * B, 40 * B, true);
        Koy(kart, sahne, 24, 24);

        for (int i = 0; i < 7; i++)
        {
            double x = 24 + (11 + i * 15) * B;
            Yaz(Dil.Kultur.DateTimeFormat.GetAbbreviatedDayName(pazartesi.AddDays(i).DayOfWeek), Duz, 11, soluk, x, 175, 0, true);
            if (g[i] != null) Yaz(g[i].Toplam == 0 ? "–" : g[i].Biten + "/" + g[i].Toplam, Duz, 11, soluk, x, 190, 0, false);
        }

        int top = g.Sum(k => k == null ? 0 : k.Biten);
        bool suruyor = pazartesi > Hafta(global::Tiktik.Simdi());
        string s1, s2; Satirlar(g, suruyor, out s1, out s2);
        string bas = bugun <= pazar ? Dil.T("Bu hafta", "This week") : Dil.T("Geçen hafta", "Last week"), ana = Dil.T(top + " iş bitirdin!", top + (top == 1 ? " task done!" : " tasks done!"));
        if (top == 0) ana = Dil.T("Henüz biten iş yok.", "Nothing done yet.");
        Yaz(bas, El, 15, soluk, 24, 222, -1, false);
        Yaz(ana, El, 24, murekkep, 24, 255, -1, false);
        Yaz(s1, El, 13, murekkep, 24, 297, -1, false);
        Yaz(s2, El, 13, murekkep, 24, 324, -1, false);
        int odak = widget.OdakKaydi.Hafta(pazartesi)[1];
        string s3 = odak == 0 ? "" : OdakPenceresi.Uzun(odak) + Dil.T(" odaklandın.", " of focus.");
        if (s3 != "") Yaz(s3, El, 13, murekkep, 24, 351, -1, false);
        AutomationProperties.SetName(pencere, (bas + ": " + ana + " " + s1 + " " + s2 + " " + s3).Trim());
        Pul(bugun <= pazar ? bugun : pazar);

        var x_ = Dugme("✕", Dil.T("Kapat", "Close"), 12, "#8B8371", pencere.Close);
        x_.Width = 26; x_.Height = 22; Koy(ustu, x_, En - 27, 6);
        kaydet = Dugme(Dil.T("Resmi kaydet", "Save picture"), Dil.T("Kartı resim olarak kaydet", "Save the card as a picture"), 12, "#B4562F", KaydetSor);
        kaydet.Width = 112; kaydet.Height = 30; Koy(ustu, kaydet, En - 24 - 112, 334);
    }

    /// Az işli haftada azarlamaz, geçen haftayla da kıyaslamaz.
    internal static void Satirlar(List<Bahce.Gun> g, bool suruyor, out string s1, out string s2)
    {
        if (!g.Any(k => k != null && k.Asama > 0)) { s1 = Dil.T("Bir iş bitince ilk filiz çıkar.", "Finish one to grow a sprout."); s2 = ""; return; }
        string[] tr = { "", " filiz", " çiçek", " ağaç" }, en = { "", " sprout", " flower", " tree" };
        string bitki = string.Join(", ", new[] { 3, 2, 1 }.Select(a => new { a, n = g.Count(k => k != null && k.Asama == a) }).Where(z => z.n > 0).Select(z => z.n + Dil.T(tr[z.a], en[z.a] + (z.n == 1 ? "" : "s"))));
        if (!g.Any(k => k != null && k.Asama > 1))
        {
            s1 = Dil.T(bitki + " büyüdü.", bitki + " came up."); s2 = suruyor ? Dil.T("Hafta daha bitmedi.", "The week is not over yet.") : Dil.T("Yeni hafta, yeni toprak.", "New week, fresh soil.");
            return;
        }
        int iyi = Enumerable.Range(0, 7).Where(i => g[i] != null).OrderByDescending(i => g[i].Biten).ThenByDescending(i => g[i].Asama).First();
        string gun = Dil.Kultur.DateTimeFormat.GetDayName((DayOfWeek)((iyi + 1) % 7));
        s1 = suruyor ? Dil.T("Şimdilik en iyi günün " + gun.ToLower(Dil.Kultur) + ".", "Best day so far: " + gun + ".") : Dil.T("En iyi günün " + EnIyi[iyi] + ".", "Your best day was " + gun + ".");
        s2 = bitki + ".";
    }

    /// Pulda verilen ad, damgada kartın günü.
    void Pul(DateTime gun)
    {
        const double x = En - 104, y = 202, w = 80, h = 92;
        Koy(kart, new Rectangle { Width = w, Height = h, Fill = Brushes.White }, x, y);
        Action<double, double> dis = delegate(double cx, double cy) { Koy(kart, new Ellipse { Width = 5, Height = 5, Fill = Firca("#F6F0E1") }, cx - 2.5, cy - 2.5); };
        for (double i = 0; i <= w; i += 8) { dis(x + i, y); dis(x + i, y + h); }
        for (double i = 0; i <= h; i += 8) { dis(x, y + i); dis(x + w, y + i); }
        var ic = new Canvas { Width = 64, Height = 62, ClipToBounds = true, Background = Firca("#F3D9A4") };
        Tiktik(ic, 32, 52, false);
        Koy(kart, ic, x + 8, y + 8);
        var adYazi = new Viewbox { MaxWidth = w - 12, Height = 14, StretchDirection = StretchDirection.DownOnly, Child = new TextBlock { Text = Dil.Kultur.TextInfo.ToUpper(widget.Adi), FontFamily = Duz, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Firca("#8A6FB0") } };
        adYazi.Measure(new Size(w - 12, 14));
        double adSol = Math.Round(x + (w - adYazi.DesiredSize.Width) / 2);
        Koy(kart, adYazi, adSol, Math.Round(y + 80 - adYazi.DesiredSize.Height / 2));
        double cx_ = Math.Min(x - 6, adSol - 22), cy_ = y + 70;
        foreach (int r in new[] { 32, 24 }) Koy(kart, new Ellipse { Width = 2 * r, Height = 2 * r, Stroke = Firca("#7C8AA8"), StrokeThickness = 2 }, cx_ - r, cy_ - r);
        Yaz(gun.Day.ToString(), Duz, 17, "#7C8AA8", cx_, cy_ - 6, 0, true);
        Yaz(Dil.Kultur.TextInfo.ToUpper(gun.ToString(gun.ToString("MMMM", Dil.Kultur).Length > 6 ? "MMM" : "MMMM", Dil.Kultur)), Duz, 9, "#7C8AA8", cx_, cy_ + 10, 0, true);
    }

    /// Ayaklarının ortası (x, y) olacak şekilde o günkü kıyafetiyle Tiktik.
    void Tiktik(Canvas c, double x, double y, bool sevinc)
    {
        Action<double, double, bool> poz;
        var t = widget.TiktikKuklasi(out poz);
        poz(0, 0, sevinc);
        RenderOptions.SetEdgeMode(t, EdgeMode.Aliased);
        t.RenderTransform = new MatrixTransform(B, 0, 0, B, x - 8 * B, y - 10 * B);
        c.Children.Add(t);
    }

    // ---------- kaydetme ----------

    void KaydetSor()
    {
        var d = new Microsoft.Win32.SaveFileDialog { Filter = "PNG|*.png", DefaultExt = ".png", FileName = "Tiktik " + pazartesi.AddDays(6).ToString("yyyy-MM-dd") + ".png",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) };
        if (d.ShowDialog(pencere) == true) kaydet.Content = Kaydet(d.FileName) ? Dil.T("Kaydedildi", "Saved") : Dil.T("Kaydedilemedi", "Could not save");
    }

    /// Kartı iki kat boyda, düğmeleri olmadan yazar.
    internal bool Kaydet(string yol)
    {
        try
        {
            TextOptions.SetTextFormattingMode(kart, TextFormattingMode.Ideal); // iki kat boyda yazılar pürüzsüz çıksın
            kart.UpdateLayout(); // yeni çizildiyse parçalar henüz yerinde değildir
            var r = new RenderTargetBitmap(En * 2, Boy * 2, 192, 192, PixelFormats.Pbgra32);
            r.Render(kart);
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(r));
            using (var f = File.Create(yol)) e.Save(f);
            return true;
        }
        catch (Exception e)
        {
            if (e is IOException || e is UnauthorizedAccessException) return false;
            throw;
        }
        finally { kart.ClearValue(TextOptions.TextFormattingModeProperty); }
    }

    // ---------- küçük yardımcılar ----------

    static Brush Firca(string s) { var f = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); f.Freeze(); return f; }
    static void Koy(Canvas c, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }

    /// hiza -1: x sol kenar, 0: x orta. y yazının ortasıdır.
    void Yaz(string s, FontFamily f, double boy, string renk, double x, double y, int hiza, bool kalin)
    {
        var t = new TextBlock { Text = s, FontFamily = f, FontSize = boy, Foreground = Firca(renk), FontWeight = kalin ? FontWeights.SemiBold : FontWeights.Normal };
        t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Koy(kart, t, Math.Round(hiza == 0 ? x - t.DesiredSize.Width / 2 : x), Math.Round(y - t.DesiredSize.Height / 2));
    }

    static Button Dugme(string metin, string aciklama, double boy, string renk, Action is_)
    {
        var b = new Button { Content = metin, FontFamily = Duz, FontSize = boy, FontWeight = FontWeights.SemiBold, Foreground = Firca(renk), ToolTip = aciklama, Cursor = Cursors.Hand };
        var c = new FrameworkElementFactory(typeof(Border)) { Name = "c" };
        c.SetValue(Border.CornerRadiusProperty, new CornerRadius(8)); c.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        if (metin != "✕") { c.SetValue(Border.BorderThicknessProperty, new Thickness(1)); c.SetValue(Border.BorderBrushProperty, Firca(renk)); }
        var p = new FrameworkElementFactory(typeof(ContentPresenter));
        p.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); p.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        c.AppendChild(p);
        var k = new ControlTemplate(typeof(Button)) { VisualTree = c };
        foreach (var o in new[] { UIElement.IsMouseOverProperty, UIElement.IsKeyboardFocusedProperty })
        {
            var tr = new Trigger { Property = o, Value = true };
            tr.Setters.Add(new Setter(Border.BackgroundProperty, Firca("#E9DFC8"), "c"));
            k.Triggers.Add(tr);
        }
        b.Template = k;
        AutomationProperties.SetName(b, aciklama);
        b.Click += delegate { is_(); };
        return b;
    }
}

public partial class Tiktik
{
    bool zarfVar; double zarfKalan;     // görünür olduğu süre biter, zarf kalkar; kart menüde durur
    static string ZarfYazisi { get { return Dil.T("Haftan hazır!", "Your week is ready!"); } }

    internal bool ZarfVar { get { return zarfVar; } }
    public void ZarfGetir() { if (!zarfVar) { zarfVar = true; zarfKalan = 180; } }

    public void ZarfBirak()
    {
        zarfVar = false;
        if (hal == Hal.Zarf) Basla(Hal.Dur, 2);
    }

    /// İşi bitince zarfı eline alıp bekler; odak sayacı açıkken araya girmez.
    bool ZarfaGec()
    {
        if (!zarfVar || !yerde || odak != Asama.Yok) return false;
        if (x + yon * 46 < alan.Left || x + yon * 46 > alan.Right) yon = -yon;
        Soyle(ZarfYazisi, 1e6);
        Basla(Hal.Zarf, 1e9);
        return true;
    }

    void ZarfBekle(double dt)
    {
        if (BosSaniye() < 20) zarfKalan -= dt; // bilgisayarın başında kimse yokken süre işlemez
        if (zarfKalan <= 0) widget.KartGoruldu();
    }

    /// Zarf elinden gidince yazısı da kalkar.
    void ZarfYazisiKalk() { if (yaziBitis > An() + 1e5 && yazi.Text == ZarfYazisi) yaziBitis = An(); }
}
