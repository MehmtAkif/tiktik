// Listenin içinde açılan rutin kutusu: adı, saati ve günleri. "Her gün" bütün günleri yakar, yeniden basınca söndürür. Var olan iş de buradan rutine çevrilir.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

public class RutinKutusu : Border
{
    readonly TextBox yazi;
    readonly TextBlock ipucu;
    readonly ToggleButton[] gunler = new ToggleButton[7];
    readonly Button herGun, tamam;
    readonly bool yeniMi;
    readonly Func<string, string, string, bool> kaydet;
    readonly SaatSatiri saat;

    /// kaydet(yazı, zaman, saat): zaman "hergun" ya da günleriyle "h135".
    public RutinKutusu(Gorev g, string ilk, string ilkSaat, Func<string, string, string, bool> kaydet, Action kapat)
    {
        this.kaydet = kaydet; yeniMi = g == null;
        CornerRadius = new CornerRadius(10); Padding = new Thickness(11, 9, 11, 11); Margin = new Thickness(4, 2, 4, 6);
        SetResourceReference(BackgroundProperty, "Ustunde");

        yazi = new TextBox { Text = ilk ?? "", MaxLength = 200, TextWrapping = TextWrapping.Wrap };
        yazi.SetResourceReference(StyleProperty, "SadeKutu");
        AutomationProperties.SetName(yazi, Dil.T("Rutinin adı", "Routine name"));
        saat = new SaatSatiri(yazi, ilkSaat, Guncelle) { Margin = new Thickness(0, 7, 0, 0) };
        ipucu = Widget.Yazi(Dil.T("Rutinin adı, örneğin kitap oku", "Routine name, such as read a book"), 13.5, "Soluk", new Thickness(2, 0, 0, 0)); ipucu.IsHitTestVisible = false;
        var yaziYeri = new Grid(); yaziYeri.Children.Add(ipucu); yaziYeri.Children.Add(yazi);

        var sira = new UniformGrid { Columns = 7, Margin = new Thickness(-3, 9, -3, 9) };
        for (int i = 0; i < 7; i++)
        {
            var d = gunler[i] = new ToggleButton { Content = Dil.IkiHarf(i + 1), IsChecked = g == null || g.tekrar != "haftalik" || g.gunler == null || g.gunler.Contains(i + 1) };
            d.SetResourceReference(StyleProperty, "GunSec");
            AutomationProperties.SetName(d, Dil.Her((DayOfWeek)((i + 1) % 7)));
            d.ToolTip = AutomationProperties.GetName(d);
            d.Checked += delegate { Guncelle(); }; d.Unchecked += delegate { Guncelle(); };
            sira.Children.Add(d);
        }

        herGun = Cip(Dil.T("Her gün", "Every day"), delegate { bool hepsi = Zaman != "hergun"; foreach (var d in gunler) d.IsChecked = hepsi; });
        tamam = Cip("", Tamamla);
        var vazgec = new Button { Content = Dil.T("Vazgeç", "Cancel"), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 4, 0) };
        vazgec.SetResourceReference(StyleProperty, "SadeDugme");
        vazgec.Click += delegate { kapat(); };
        var alt = new DockPanel { LastChildFill = false };
        foreach (var d in new[] { tamam, vazgec }) { DockPanel.SetDock(d, Dock.Right); alt.Children.Add(d); }
        alt.Children.Add(herGun);

        var ic = new StackPanel(); ic.Children.Add(yaziYeri); ic.Children.Add(saat); ic.Children.Add(sira); ic.Children.Add(alt);
        Child = ic;
        yazi.TextChanged += delegate { Guncelle(); };
        PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { e.Handled = true; kapat(); }
            else if (e.Key == Key.Enter && e.OriginalSource == yazi) { e.Handled = true; Tamamla(); }
        };
        Guncelle();
    }

    static Button Cip(string ad, Action is_)
    {
        var d = new Button { Content = ad };
        d.SetResourceReference(StyleProperty, "Cip");
        d.Click += delegate { is_(); };
        return d;
    }

    /// Gün seçilmediyse "h".
    internal string Zaman
    {
        get { string s = string.Concat(Enumerable.Range(1, 7).Where(i => gunler[i - 1].IsChecked == true)); return s.Length == 7 ? "hergun" : "h" + s; }
    }

    internal bool Yaziyor { get { return IsKeyboardFocusWithin; } }
    internal void Odaklan() { yazi.Focus(); yazi.CaretIndex = yazi.Text.Length; BringIntoView(); }

    bool Hazir { get { return yazi.Text.Trim().Length > 0 && Zaman != "h"; } }

    void Guncelle()
    {
        if (tamam == null) return; // kurulurken
        ipucu.Visibility = yazi.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        herGun.Tag = Zaman == "hergun" ? "secili" : null;
        saat.Guncelle(Zaman == "hergun" || Zaman.Contains(Widget.HaftaGunu(Widget.Bugun()).ToString()));
        tamam.Content = Zaman == "h" ? Dil.T("Gün seç", "Pick a day") : yeniMi ? Dil.T("Ekle", "Add") : Dil.T("Kaydet", "Save");
        tamam.IsEnabled = Hazir;
        tamam.Tag = tamam.IsEnabled ? "secili" : null;
    }

    void Tamamla() { if (Hazir) kaydet(saat.Metin, Zaman, saat.Saat); }
}
