// Saatli işler: yazıdaki saati bulur, işin ne zaman haber vereceğini hesaplar, yazarken altta çıkan satırı çizer.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

/// "ders çalış 18:00", "ders çalış saat 18", "18.30 ders çalış", "call mom at 6pm". Emin olmadığında dokunmaz.
static class SaatBul
{
    const string Ek = @"(?:['’]?(?:de|da|te|ta))?[.,;]?$";
    static readonly Regex Iki = new Regex(@"^(\d{1,2}):(\d\d)(am|pm)?" + Ek, RegexOptions.IgnoreCase),
        Nokta = new Regex(@"^(\d\d)\.(\d\d)" + Ek, RegexOptions.IgnoreCase), Yalin = new Regex(@"^(\d{1,2})(?:[.:](\d\d))?" + Ek, RegexOptions.IgnoreCase),
        Ogle = new Regex(@"^(\d{1,2})(am|pm)[.,;]?$", RegexOptions.IgnoreCase);
    static readonly string[] Birim = { "tl", "lira", "litre", "lt", "kg", "km", "cm", "gr", "gram", "dakika", "dk", "saat", "sayfa", "soru", "puan", "euro", "dolar", "kilo", "metre", "min", "minutes", "hours", "usd" };
    static readonly string[] Sayi = { "yarım", "bir", "iki", "üç", "dört", "beş", "altı", "her", "kaç", "birkaç" };

    static string Yaz(string sa, string dk, string yari)
    {
        int s = int.Parse(sa), d = string.IsNullOrEmpty(dk) ? 0 : int.Parse(dk);
        if (!string.IsNullOrEmpty(yari))
        {
            if (s < 1 || s > 12) return null;
            s = s % 12 + (yari.ToLowerInvariant() == "pm" ? 12 : 0);
        }
        return s > 23 || d > 59 ? null : s.ToString("00") + ":" + d.ToString("00");
    }

    /// Saati "18:00" biçiminde döner, yoksa null. "kalan" saati çıkmış yazıdır. İki saat varsa hangisi olduğu belli değildir, karışmaz.
    internal static string Bul(string metin, out string kalan)
    {
        kalan = metin;
        var k = (metin ?? "").Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        string bulunan = null; int yer = 0, boy = 0;
        for (int i = 0; i < k.Length; )
        {
            int n; string z = Oku(k, i, out n);
            if (z == null) { i++; continue; }
            if (bulunan != null) return null;
            bulunan = z; yer = i; boy = n; i += n;
        }
        if (bulunan == null || boy == k.Length) return null;
        if (yer > 0 && "-–".Contains(k[yer - 1]) || yer + boy < k.Length && "-–".Contains(k[yer + boy])) return null;
        if (yer + boy < k.Length && new[] { "kadar", "önce", "sonra" }.Contains(k[yer + boy].ToLower(CultureInfo.GetCultureInfo("tr-TR")).Trim('.', ','))) return null;
        kalan = string.Join(" ", k.Take(yer).Concat(k.Skip(yer + boy)));
        return bulunan;
    }

    static string Oku(string[] k, int i, out int n)
    {
        n = 1;
        string soz = k[i].ToLowerInvariant(), once = i > 0 ? k[i - 1].ToLowerInvariant() : "", sonra = i + 1 < k.Length ? k[i + 1].ToLowerInvariant().Trim('.', ',', ';') : "";
        Match m;
        if (soz == "saat" && sonra != "" && !Regex.IsMatch(once, @"^[\d.,]+$") && !Sayi.Contains(once))
        {
            m = Yalin.Match(k[i + 1]);
            string birim = i + 2 < k.Length ? k[i + 2].ToLowerInvariant().Trim('.', ',', ';') : "";
            if (m.Success && !Birim.Contains(birim)) { n = 2; return Yaz(m.Groups[1].Value, m.Groups[2].Value, null); }
            return null;
        }
        int on = soz == "at" && sonra != "" ? 1 : 0;      // "at 18:00", "at 6pm"
        if (on == 1) { soz = k[i + 1]; sonra = i + 2 < k.Length ? k[i + 2].ToLowerInvariant().Trim('.', ',', ';') : ""; n = 2; }
        m = Ogle.Match(soz);
        if (m.Success) return Yaz(m.Groups[1].Value, null, m.Groups[2].Value);
        m = Iki.Match(soz);
        if (m.Success)
        {
            string yari = m.Groups[3].Value;
            if (yari == "" && (sonra == "am" || sonra == "pm")) { yari = sonra; n++; }
            return Yaz(m.Groups[1].Value, m.Groups[2].Value, yari);
        }
        m = Nokta.Match(soz);                              // noktalı yazılış ("18.30") yalnız başta ya da sonda, ölçü değilse
        if (m.Success && (i == 0 || i + n == k.Length) && !Birim.Contains(sonra)) return Yaz(m.Groups[1].Value, m.Groups[2].Value, null);
        return null;
    }

    /// İşin yazısından saati ayırıp saat alanına koyar. "Ders çalış #Okul 18:00" yazılışında saat notun sonundadır.
    internal static string Ayir(Gorev g)
    {
        string k, z = Bul(g.metin, out k);
        if (z != null) g.metin = k;
        else if (g.not != null && (z = Bul(g.not, out k)) != null)
        {
            if (g.not.Trim().StartsWith(k)) g.not = k; else z = null;
        }
        return g.saat = z;
    }

    /// "18:00'de", "20:30'da", "09:05'te": ek, en son okunan sayıya uyar.
    internal static string Ekli(string saat)
    {
        int s = int.Parse(saat.Substring(0, 2)), d = int.Parse(saat.Substring(3)), n = d > 0 ? d : s;
        string birler = "da,de,de,te,te,te,da,de,de,da", onlar = "da,da,de,da,ta,de";
        return saat + "'" + (n % 10 > 0 || n == 0 ? birler.Split(',')[n % 10] : onlar.Split(',')[n / 10]);
    }

    /// O gün geçerli saati. Önceki günden kalan tek seferlik işin saati geçmiştir, yeniden çalmaz.
    internal static string Gunun(Gorev g, DateTime gun) { return g.tekrar != "yok" || g.tarih == Widget.Anahtar(gun) ? g.saat : null; }

    static DateTime? An(string saat, DateTime gun)
    {
        TimeSpan t;
        return TimeSpan.TryParseExact(saat, @"hh\:mm", CultureInfo.InvariantCulture, out t) ? gun + t : (DateTime?)null;
    }

    internal static bool Gecti(Gorev g, DateTime simdi) { var a = An(Gunun(g, simdi.Date), simdi.Date); return a.HasValue && a <= simdi; }

    /// O gün haber vereceği an; haberi alındıysa ya da saati yoksa null. Ertelendiyse haber alanında yeni saati de yazar.
    internal static DateTime? Haber(Gorev g, DateTime gun)
    {
        string bugun = Widget.Anahtar(gun), saat = Gunun(g, gun);
        if (saat == null || g.haber == bugun) return null;
        return An(g.haber != null && g.haber.StartsWith(bugun + " ") ? g.haber.Substring(11) : saat, gun);
    }

    /// Saati o gün zaten geçmiş bir iş eklenince ya da değişince hemen çalmasın.
    internal static void GecmisiSustur(Gorev g, DateTime simdi) { var a = Haber(g, simdi.Date); if (a.HasValue && a <= simdi) g.haber = Widget.Anahtar(simdi); }
}

/// Yazı kutusunun altındaki saat düğmesi. Saat yokken "Saat ekle" yazar, basınca seçici açılır. Yazının içindeki saati de tanır.
/// ✕ ile kaldırılınca yazı olduğu gibi kalır. Kutunun odağını almaz.
public class SaatSatiri : StackPanel
{
    readonly TextBox kutu;
    readonly Action degisti;
    readonly bool kisa;
    readonly Button dugme, kaldir;
    readonly TextBlock yazi;
    readonly Path simge;
    string yazida, kaldirilan, secilen;    // kaldirilan: yazıda duruyor ama saat sayılmıyor

    bool Yazili { get { return yazida != null && yazida != kaldirilan; } }

    /// "18:00" ya da "". Kaydederken Metin ile birlikte Widget.Yaz'a verilir.
    internal string Saat { get { return (Yazili ? yazida : secilen) ?? ""; } }
    internal string Metin { get { if (!Yazili) return kutu.Text; var g = Oku(); return Widget.Birlestir(g); } }

    /// ilk: işin şimdiki saati. Yazıda zaten duran saat, işin adının parçasıdır. kisa: dar yerde yalnız saat yazar.
    public SaatSatiri(TextBox kutu, string ilk, Action degisti, bool kisa = false)
    {
        this.kutu = kutu; this.degisti = degisti; this.kisa = kisa;
        secilen = string.IsNullOrEmpty(ilk) ? null : ilk;
        kaldirilan = Oku().saat;
        Orientation = Orientation.Horizontal;
        simge = new Path { Data = Geometry.Parse("M6.5,1 A5.5,5.5 0 1 1 6.49,1 Z M6.5,3.6 V6.8 L8.7,8"), StrokeThickness = 1.3, Width = 13, Height = 13, Margin = new Thickness(0, 1, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        yazi = Widget.Yazi("", 12.5, "Soluk", new Thickness(0)); yazi.VerticalAlignment = VerticalAlignment.Center; yazi.TextWrapping = TextWrapping.NoWrap;
        var ic = new StackPanel { Orientation = Orientation.Horizontal }; ic.Children.Add(simge); ic.Children.Add(yazi);
        dugme = new Button { Content = ic, Focusable = false, Padding = new Thickness(9, 4, 10, 5) };
        dugme.SetResourceReference(StyleProperty, "Cip");
        dugme.Click += delegate { SaatSecici.Ac(dugme, Saat, Sec, degisti); };
        kaldir = new Button { Content = "✕", FontSize = 10, Padding = new Thickness(7, 4, 7, 4), Margin = new Thickness(2, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Focusable = false };
        kaldir.SetResourceReference(StyleProperty, "SadeDugme");
        Widget.IpucuVer(kaldir, Dil.T("Saati kaldır", "Remove the time"));
        kaldir.Click += delegate { Sec(null); };
        Children.Add(dugme); Children.Add(kaldir);
    }

    Gorev Oku() { var g = new Gorev(); Widget.Ayir(kutu.Text, g); SaatBul.Ayir(g); return g; }

    void Sec(string s)
    {
        if (s == null) kaldirilan = yazida;
        else if (Yazili) { kutu.Text = Metin; kutu.CaretIndex = kutu.Text.Length; } // seçilen saat, yazılmış olanın yerine geçer
        secilen = s;
        degisti();
    }

    internal void Sifirla() { secilen = kaldirilan = null; }

    /// bugun: iş bugün de görünecek mi; saati geçtiyse bunu söyler.
    internal void Guncelle(bool bugun)
    {
        yazida = Oku().saat;
        if (yazida == null) kaldirilan = null;
        string s = Saat;
        bool var = s != "", gecti = var && bugun && string.CompareOrdinal(s, Tiktik.Simdi().ToString("HH:mm", CultureInfo.InvariantCulture)) <= 0;
        yazi.Text = !var ? Dil.T("Saat ekle", "Add a time") : kisa ? (gecti ? Dil.Gecti(s) : s)
            : gecti ? Dil.T(s + " bugün geçti, haber vermez", s + " has passed today") : Dil.T(SaatBul.Ekli(s) + " haber verir", "Reminds you at " + s);
        yazi.FontWeight = var ? FontWeights.SemiBold : FontWeights.Normal;
        string renk = var && !gecti ? "Vurgu" : "Soluk";
        yazi.SetResourceReference(TextBlock.ForegroundProperty, renk); simge.SetResourceReference(Shape.StrokeProperty, renk);
        kaldir.Visibility = var ? Visibility.Visible : Visibility.Collapsed;
        Widget.IpucuVer(dugme, var ? Dil.T("Saati değiştir", "Change the time") : Dil.T("Saat ekle", "Add a time"));
    }
}

/// Saatin tıklanarak seçildiği küçük pencere. Aynı anda bir tane açıktır, klavye odağını almaz.
static class SaatSecici
{
    static Popup acik;
    static UIElement sonHedef; static DateTime sonKapanis;

    internal static bool Acik { get { return acik != null; } }
    internal static FrameworkElement Icerik { get { return acik == null ? null : (FrameworkElement)acik.Child; } }
    internal static bool Kapat() { if (acik == null) return false; var p = acik; acik = null; p.IsOpen = false; return true; }

    /// secildi her tıklamada çağrılır, null ise saat kaldırılmıştır.
    internal static void Ac(UIElement hedef, string ilk, Action<string> secildi, Action kapaninca, bool altta = false)
    {
        Kapat();
        if (hedef == sonHedef && (DateTime.UtcNow - sonKapanis).TotalMilliseconds < 250) { sonHedef = null; return; } // aynı düğmeye basınca kapansın, yeniden açılmasın
        string saat = string.IsNullOrEmpty(ilk) ? null : ilk;
        var p = acik = new Popup { PlacementTarget = hedef, Placement = altta ? PlacementMode.Bottom : PlacementMode.Top, StaysOpen = false, AllowsTransparency = true, Focusable = false };
        var ic = new StackPanel { Width = 216 };
        var bas = Widget.Yazi("", 21, "Yazi", new Thickness(2, 0, 0, 6)); bas.FontFamily = new FontFamily("Georgia");
        ic.Children.Add(bas);
        var saatler = new Button[24]; var dakikalar = new Button[12];
        Button tamam = null, kaldir = null;
        Action ciz = delegate
        {
            bas.Text = saat ?? Dil.T("Saat seç", "Pick a time");
            for (int i = 0; i < 24; i++) saatler[i].Tag = saat != null && int.Parse(saat.Substring(0, 2)) == i ? "secili" : null;
            for (int i = 0; i < 12; i++) { dakikalar[i].Tag = saat != null && int.Parse(saat.Substring(3)) == i * 5 ? "secili" : null; dakikalar[i].IsEnabled = saat != null; dakikalar[i].Opacity = saat == null ? 0.45 : 1; }
            tamam.IsEnabled = saat != null; tamam.Tag = saat == null ? null : "secili";
            kaldir.Visibility = saat == null ? Visibility.Collapsed : Visibility.Visible;
        };
        Func<string, string, Thickness, Action, Button> dugme = delegate(string yazi, string ad, Thickness bosluk, Action is_)
        {
            var d = new Button { Content = yazi, Padding = bosluk, Margin = new Thickness(1.5), Focusable = false };
            d.SetResourceReference(FrameworkElement.StyleProperty, "Cip");
            AutomationProperties.SetName(d, ad);
            d.Click += delegate { is_(); };
            return d;
        };
        Action<string, Button[], int> izgara = delegate(string ad, Button[] l, int adim)
        {
            ic.Children.Add(Widget.Yazi(ad, 11.5, "Soluk", new Thickness(3, 2, 0, 3)));
            var iz = new UniformGrid { Columns = 6, Margin = new Thickness(0, 0, 0, 6) };
            for (int i = 0; i < l.Length; i++)
            {
                string iki = (i * adim).ToString("00");
                l[i] = dugme(iki, ad + " " + iki, new Thickness(0, 0, 0, 1), delegate { saat = adim == 1 ? iki + ":" + (saat == null ? "00" : saat.Substring(3)) : saat.Substring(0, 3) + iki; secildi(saat); ciz(); });
                l[i].Height = 29; // boşluğuyla 36x32: %125 ve %150 ölçekte de eşit aralık
                iz.Children.Add(l[i]);
            }
            ic.Children.Add(iz);
        };
        izgara(Dil.T("Saat", "Hour"), saatler, 1);
        izgara(Dil.T("Dakika", "Minute"), dakikalar, 5);
        tamam = dugme(Dil.T("Tamam", "Done"), Dil.T("Saat tamam", "Time done"), new Thickness(14, 4, 14, 5), delegate { Kapat(); });
        kaldir = dugme(Dil.T("Saati kaldır", "Remove the time"), Dil.T("Seçilen saati kaldır", "Remove the picked time"), new Thickness(6, 4, 6, 5), delegate { saat = null; secildi(null); Kapat(); });
        kaldir.SetResourceReference(FrameworkElement.StyleProperty, "SadeDugme");
        var alt = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 2, 0, 0) };
        DockPanel.SetDock(tamam, Dock.Right); alt.Children.Add(tamam); alt.Children.Add(kaldir);
        ic.Children.Add(alt);
        ciz();

        var kutu = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(11, 9, 11, 11), Margin = new Thickness(0, 4, 0, 4), Child = ic, UseLayoutRounding = true, SnapsToDevicePixels = true };
        kutu.SetResourceReference(Border.BackgroundProperty, "Zemin"); kutu.SetResourceReference(Border.BorderBrushProperty, "Cizgi");
        TextElement.SetFontFamily(kutu, new FontFamily("Segoe UI"));
        TextOptions.SetTextFormattingMode(kutu, TextFormattingMode.Display);
        p.Child = kutu;

        var w = Window.GetWindow(hedef);
        KeyEventHandler tus = delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && Kapat()) e.Handled = true; else if (e.Key == Key.Enter) Kapat();
        };
        EventHandler gitti = delegate { p.IsOpen = false; };    // başka programa geçilince açık kalmasın
        if (w != null) { w.PreviewKeyDown += tus; w.Deactivated += gitti; w.Closed += gitti; }
        bool bitti = false;
        p.Closed += delegate
        {
            if (bitti) return;
            bitti = true;
            if (acik == p) { acik = null; sonHedef = hedef; sonKapanis = DateTime.UtcNow; } // dışarıya basılarak kapandı
            if (w != null) { w.PreviewKeyDown -= tus; w.Deactivated -= gitti; w.Closed -= gitti; }
            kapaninca();
        };
        p.IsOpen = true;
    }
}
