// Odak penceresi: süreler burada ayarlanır, çalışırken ve molada aynı pencere kalan süreyi gösterir. Sayacın kendisi Odak.cs içinde.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

public partial class OdakPenceresi : Pencerecik
{
    const int B = 5;
    static readonly int[][] Hazirlar = { new[] { 25, 5 }, new[] { 50, 10 }, new[] { 90, 15 } };

    string cizilen;                 // pencerenin gösterdiği durum; değişince baştan çizilir
    TextBlock sure;
    TextBox sureKutusu;
    Action<bool> oynat;
    bool kare;

    public OdakPenceresi(Widget w, Action kapandi) : base(w, kapandi)
    {
        pencere.Width = 350;
        BaslikKur();
        pencere.Closing += delegate { SureyiAl(); };
    }

    Tiktik T { get { return widget.Maskot; } }
    string Durum { get { return T.Odak + "|" + T.OdakDurdu + "|" + T.Tur; } }
    internal static string SureYazisi(int sn) { return sn / 60 + ":" + (sn % 60).ToString("00"); }

    /// Sayaç işledikçe saniyede bir, durum değişince hemen çağrılır.
    internal void Guncelle()
    {
        if (!pencere.IsVisible) return;
        if (Durum != cizilen) { Ciz(); return; }
        if (T.Odak == Tiktik.Asama.Yok || T.OdakDurdu) return;
        if (T.Odak != Tiktik.Asama.Bekleme) sure.Text = SureYazisi(T.OdakKalan);
        kare = !kare; oynat(kare);
    }

    /// Süre kutusuna yazarken Esc pencereyi değil yazıyı kapatır, hafta sayfasından ana sayfaya döner.
    protected override bool Esc()
    {
        if (hafta.HasValue) { Sayfa(null); return true; }
        if (sureKutusu == null || !sureKutusu.IsKeyboardFocused) return false;
        sureKutusu.Text = ""; Keyboard.ClearFocus();
        return true;
    }

    protected override void Doldur()
    {
        cizilen = Durum; sureKutusu = null;
        if (T.Odak != Tiktik.Asama.Yok) hafta = null;
        geri.Visibility = hafta.HasValue ? Visibility.Visible : Visibility.Collapsed;
        geri.ToolTip = Dil.T("Geri", "Back"); AutomationProperties.SetName(geri, Dil.T("Geri", "Back"));
        ad.Margin = new Thickness(hafta.HasValue ? 24 : 0, 0, 0, 0);
        if (hafta.HasValue) { HaftaSayfasi(); return; }
        ad.Text = Dil.T("Odak", "Focus");
        bool calisma = T.Odak == Tiktik.Asama.Calisma || T.Odak == Tiktik.Asama.Yok;
        var sahne = new Canvas { Width = 280, Height = 116 };
        RenderOptions.SetEdgeMode(sahne, EdgeMode.Aliased);
        var c = T.OdakResmi(!calisma, out oynat);
        c.RenderTransform = new ScaleTransform(B, B);
        Canvas.SetLeft(c, 140 - 8 * B); Canvas.SetTop(c, 114 - (calisma ? 13 : 10) * B);
        sahne.Children.Add(c);
        icerik.Children.Add(sahne);
        if (T.Odak == Tiktik.Asama.Yok) Hazir(); else Suruyor();
    }

    // ---------- başlamadan önce ----------

    void Hazir()
    {
        var a = widget.Ayar;
        sureKutusu = new TextBox { TextAlignment = TextAlignment.Center, ToolTip = Dil.T("Tıkla, dakikayı yaz", "Click to type the minutes"), VerticalAlignment = VerticalAlignment.Center };
        sureKutusu.SetResourceReference(FrameworkElement.StyleProperty, "SadeKutu");
        sureKutusu.FontFamily = new FontFamily("Georgia"); sureKutusu.FontSize = 54;
        AutomationProperties.SetName(sureKutusu, Dil.T("Çalışma süresi, dakika", "Work length in minutes"));
        var kutu = sureKutusu;
        var cipler = new List<Button>(); var yazilar = new List<Action>();
        Action goster = delegate
        {
            kutu.Text = SureYazisi(a.odakDk * 60);
            for (int i = 0; i < cipler.Count; i++) cipler[i].Tag = a.odakDk == Hazirlar[i][0] && a.molaDk == Hazirlar[i][1] ? "secili" : null;
            foreach (var y in yazilar) y();
        };
        Action degisti = delegate { widget.AyarKaydet(); goster(); };

        kutu.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (!kutu.IsKeyboardFocused) { e.Handled = true; kutu.Focus(); } };
        kutu.GotKeyboardFocus += delegate { kutu.MaxLength = 3; kutu.Text = a.odakDk.ToString(); kutu.SelectAll(); };
        kutu.PreviewTextInput += delegate(object s, TextCompositionEventArgs e) { e.Handled = !e.Text.All(char.IsDigit); };
        kutu.LostKeyboardFocus += delegate { SureyiAl(); goster(); };

        var satir = new DockPanel { Margin = new Thickness(8, 6, 8, 0) };
        var eksi = Yuvarlak("−", Dil.T("Çalışmayı kısalt", "Shorter work"), delegate { a.odakDk = Adim(a.odakDk, -1); degisti(); });
        var arti = Yuvarlak("+", Dil.T("Çalışmayı uzat", "Longer work"), delegate { a.odakDk = Adim(a.odakDk, 1); degisti(); });
        DockPanel.SetDock(eksi, Dock.Left); DockPanel.SetDock(arti, Dock.Right);
        satir.Children.Add(eksi); satir.Children.Add(arti); satir.Children.Add(kutu);
        icerik.Children.Add(satir);

        var sira = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 10) };
        foreach (var h in Hazirlar)
        {
            var hazir = h;
            var d = Dugme(h[0] + " / " + h[1], "Cip", delegate { a.odakDk = hazir[0]; a.molaDk = hazir[1]; degisti(); });
            d.Margin = new Thickness(3, 0, 3, 0);
            AutomationProperties.SetName(d, Dil.T(h[0] + " dakika çalışma, " + h[1] + " dakika mola", h[0] + " minutes of work, " + h[1] + " minutes of break"));
            cipler.Add(d); sira.Children.Add(d);
        }
        icerik.Children.Add(sira);

        icerik.Children.Add(Dakika(Dil.T("Mola", "Break"), null, yazilar, delegate { return a.molaDk; }, delegate(int d) { a.molaDk = d; degisti(); }));
        icerik.Children.Add(Dakika(Dil.T("Uzun mola", "Long break"), Dil.T("  (" + Tiktik.TurSayisi + " turda bir)", "  (every " + Tiktik.TurSayisi + "th)"), yazilar,
            delegate { return a.uzunMolaDk; }, delegate(int d) { a.uzunMolaDk = d; degisti(); }));

        var basla = Dugme(Dil.T("Başla", "Start"), "TuruncuDugme", T.OdakBaslat);
        basla.Margin = new Thickness(8, 12, 8, 2);
        kutu.PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; basla.Focus(); } };
        icerik.Children.Add(basla);

        OzetDugmesi();
        goster();
    }

    /// Kutuya yazılan dakikayı ayara geçirir; boş ya da anlamsızsa eskisi kalır.
    void SureyiAl()
    {
        int d;
        if (sureKutusu == null || !int.TryParse(sureKutusu.Text, out d) || d < 1) return;
        d = Math.Min(d, 180);
        if (d == widget.Ayar.odakDk) return;
        widget.Ayar.odakDk = d; widget.AyarKaydet();
    }

    /// 10 dakikanın altında birer, üstünde beşer gider.
    internal static int Adim(int dk, int yon)
    {
        int y = yon > 0 ? dk < 10 ? dk + 1 : dk / 5 * 5 + 5 : dk <= 10 ? dk - 1 : (dk - 1) / 5 * 5;
        return Math.Max(1, Math.Min(y, 180));
    }

    static Button Yuvarlak(string yazi, string aciklama, Action is_)
    {
        var d = Dugme(yazi, "YuvarlakDugme", is_);
        d.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetName(d, aciklama);
        return d;
    }

    static FrameworkElement Dakika(string metin, string ek, List<Action> yazilar, Func<int> al, Action<int> ver)
    {
        var deger = Widget.Yazi("", 13.5, "Yazi", new Thickness(0));
        deger.Width = 56; deger.TextAlignment = TextAlignment.Center; deger.VerticalAlignment = VerticalAlignment.Center;
        yazilar.Add(delegate { deger.Text = al() + Dil.T(" dk", " min"); });
        var sag = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (int yon in new[] { -1, 1 })
        {
            int y = yon;
            var d = Yuvarlak(y < 0 ? "−" : "+", metin + (y < 0 ? Dil.T(": kısalt", ": shorter") : Dil.T(": uzat", ": longer")), delegate { ver(Adim(al(), y)); });
            d.Width = d.Height = 24; d.FontSize = 14;
            if (y > 0) sag.Children.Add(deger);
            sag.Children.Add(d);
        }
        return Satir(metin, ek, sag);
    }

    static FrameworkElement Satir(string metin, string ek, FrameworkElement sag)
    {
        var s = new DockPanel { Margin = new Thickness(8, 4, 8, 4), MinHeight = 26, LastChildFill = true };
        DockPanel.SetDock(sag, Dock.Right); sag.VerticalAlignment = VerticalAlignment.Center;
        var t = Widget.Yazi(metin, 13.5, "Yazi", new Thickness(0)); t.VerticalAlignment = VerticalAlignment.Center;
        if (ek != null) { var r = new System.Windows.Documents.Run(ek); r.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Soluk"); t.Inlines.Add(r); }
        s.Children.Add(sag); s.Children.Add(t);
        return s;
    }

    // ---------- çalışırken ve molada ----------

    void Suruyor()
    {
        bool calisma = T.Odak == Tiktik.Asama.Calisma, bekleme = T.Odak == Tiktik.Asama.Bekleme, uzun = T.Tur >= Tiktik.TurSayisi;
        sure = Orta(SureYazisi(bekleme ? widget.Ayar.odakDk * 60 : T.OdakKalan), 54, T.OdakDurdu ? "Soluk" : "Yazi", 6);
        sure.FontFamily = new FontFamily("Georgia");
        icerik.Children.Add(sure);

        var noktalar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 6) };
        for (int i = 0; i < Tiktik.TurSayisi; i++) noktalar.Children.Add(Nokta(i < T.Tur ? 2 : calisma && i == T.Tur ? 1 : 0));
        icerik.Children.Add(noktalar);

        int mola = T.Tur + 1 >= Tiktik.TurSayisi ? widget.Ayar.uzunMolaDk : widget.Ayar.molaDk, no = T.Tur + 1;
        string alt = T.OdakDurdu ? Dil.T("Ara verdin", "Paused")
            : calisma ? no >= Tiktik.TurSayisi ? Dil.T(no + ". tur, sonra " + mola + " dakika uzun mola", "Round " + no + ", then a " + mola + "-minute long break")
                : Dil.T(no + ". tur, sonra " + mola + " dakika mola", "Round " + no + ", then a " + mola + "-minute break")
            : bekleme ? Dil.T("Mola bitti, hazır olunca başla", "Break is over, start when you are ready")
            : (uzun ? Dil.T("Uzun mola, ", "Long break, ") : Dil.T("Mola, ", "Break, ")) + T.Tur + Dil.T(" tur tamam", T.Tur == 1 ? " round done" : " rounds done");
        icerik.Children.Add(Orta(alt, 12.5, "Soluk", 0));

        var birak = Dugme(bekleme ? Dil.T("Bitir", "Finish") : Dil.T("Bırak", "Stop"), "CerceveDugme", T.OdakBirak);
        var ana = calisma ? Dugme(T.OdakDurdu ? Dil.T("Devam et", "Resume") : Dil.T("Duraklat", "Pause"), T.OdakDurdu ? "TuruncuDugme" : "CerceveDugme", T.OdakDuraklat)
            : Dugme(bekleme ? Dil.T("Sıradaki tur", "Next round") : Dil.T("Molayı geç", "Skip the break"), "TuruncuDugme", T.OdakBaslat);
        var ikili = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(4, 16, 4, 2) };
        foreach (var d in new[] { ana, birak }) { d.Margin = new Thickness(4, 0, 4, 0); ikili.Children.Add(d); }
        icerik.Children.Add(ikili);
    }

    static TextBlock Orta(string metin, double boy, string renk, double ust)
    {
        var t = Widget.Yazi(metin, boy, renk, new Thickness(8, ust, 8, 0));
        t.TextAlignment = TextAlignment.Center;
        return t;
    }

    /// 0 boş, 1 yarım (süren tur), 2 dolu.
    static FrameworkElement Nokta(int dolu)
    {
        var g = new Grid { Width = 11, Height = 11, Margin = new Thickness(4, 0, 4, 0) };
        var halka = new Ellipse { StrokeThickness = 1.5 };
        halka.SetResourceReference(Shape.StrokeProperty, dolu > 0 ? "Vurgu" : "Kutu");
        if (dolu == 2) halka.SetResourceReference(Shape.FillProperty, "Vurgu");
        g.Children.Add(halka);
        if (dolu == 1) { var y = new Path { Data = Geometry.Parse("M5.5,0 A5.5,5.5 0 0 0 5.5,11 Z") }; y.SetResourceReference(Shape.FillProperty, "Vurgu"); g.Children.Add(y); }
        return g;
    }
}

/// Günlerin odak kaydı, odak.json: "2027-01-05": [biten tur, dakika]. Kişiseldir, depoya girmez.
public class OdakKaydi
{
    readonly string yol;
    readonly SortedDictionary<string, int[]> gunler = new SortedDictionary<string, int[]>(StringComparer.Ordinal);

    public OdakKaydi(string klasor)
    {
        yol = System.IO.Path.Combine(klasor, "odak.json");
        if (!File.Exists(yol)) return;
        try
        {
            foreach (var k in new JavaScriptSerializer().Deserialize<Dictionary<string, int[]>>(File.ReadAllText(yol, Encoding.UTF8)))
                if (k.Value != null && k.Value.Length == 2) gunler[k.Key] = k.Value;
        }
        catch { gunler.Clear(); try { File.Copy(yol, yol + ".bozuk", true); } catch { } }
    }

    public int[] Al(DateTime gun) { int[] x; return gunler.TryGetValue(Widget.Anahtar(gun), out x) ? x : new[] { 0, 0 }; }

    /// Haftanın toplam turu ve dakikası.
    public int[] Hafta(DateTime pazartesi)
    {
        var l = Enumerable.Range(0, 7).Select(i => Al(pazartesi.AddDays(i))).ToList();
        return new[] { l.Sum(x => x[0]), l.Sum(x => x[1]) };
    }

    /// Kaydı olan ilk gün.
    public DateTime? Ilk
    {
        get
        {
            DateTime g;
            foreach (var k in gunler) if (k.Value[1] > 0 && DateTime.TryParseExact(k.Key, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out g)) return g;
            return null;
        }
    }

    public void Ekle(DateTime gun, int tur, int dakika)
    {
        var e = Al(gun);
        gunler[Widget.Anahtar(gun)] = new[] { e[0] + tur, e[1] + dakika };
        try
        {
            string gecici = yol + ".tmp";
            File.WriteAllText(gecici, "{\n" + string.Join(",\n", gunler.Select(k => "  \"" + k.Key + "\": [" + k.Value[0] + ", " + k.Value[1] + "]")) + "\n}\n", new UTF8Encoding(false));
            if (File.Exists(yol)) File.Replace(gecici, yol, null); else File.Move(gecici, yol);
        }
        catch { } // kayıt yazılamasa da sayaç işler
    }
}
