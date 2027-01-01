// Listenin içinde açılan rutin kutusu: adı ve günleri. Gün seçilmezse her gündür. Var olan iş de buradan rutine çevrilir.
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
    readonly Func<string, string, bool> kaydet;

    /// kaydet(yazı, zaman): zaman "hergun" ya da günleriyle "h135".
    public RutinKutusu(Gorev g, string ilk, Func<string, string, bool> kaydet, Action kapat)
    {
        this.kaydet = kaydet;
        CornerRadius = new CornerRadius(10); Padding = new Thickness(11, 9, 11, 11); Margin = new Thickness(4, 2, 4, 6);
        SetResourceReference(BackgroundProperty, "Ustunde");

        yazi = new TextBox { Text = ilk ?? "", MaxLength = 200, TextWrapping = TextWrapping.Wrap };
        yazi.SetResourceReference(StyleProperty, "SadeKutu");
        AutomationProperties.SetName(yazi, Dil.T("Rutinin adı", "Routine name"));
        ipucu = Widget.Yazi(Dil.T("Rutinin adı, örneğin kitap oku", "Routine name, such as read a book"), 13.5, "Soluk", new Thickness(2, 0, 0, 0)); ipucu.IsHitTestVisible = false;
        var yaziYeri = new Grid(); yaziYeri.Children.Add(ipucu); yaziYeri.Children.Add(yazi);

        var sira = new UniformGrid { Columns = 7, Margin = new Thickness(-3, 9, -3, 9) };
        for (int i = 0; i < 7; i++)
        {
            var d = gunler[i] = new ToggleButton { Content = Dil.IkiHarf(i + 1), IsChecked = g != null && g.tekrar == "haftalik" && g.gunler != null && g.gunler.Contains(i + 1) };
            d.SetResourceReference(StyleProperty, "GunSec");
            AutomationProperties.SetName(d, Dil.Her((DayOfWeek)((i + 1) % 7)));
            d.ToolTip = AutomationProperties.GetName(d);
            d.Checked += delegate { Guncelle(); }; d.Unchecked += delegate { Guncelle(); };
            sira.Children.Add(d);
        }

        herGun = Cip(Dil.T("Her gün", "Every day"), delegate { foreach (var d in gunler) d.IsChecked = false; Guncelle(); });
        tamam = Cip(g == null ? Dil.T("Ekle", "Add") : Dil.T("Kaydet", "Save"), Tamamla);
        var vazgec = new Button { Content = Dil.T("Vazgeç", "Cancel"), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 4, 0) };
        vazgec.SetResourceReference(StyleProperty, "SadeDugme");
        vazgec.Click += delegate { kapat(); };
        var alt = new DockPanel { LastChildFill = false };
        foreach (var d in new[] { tamam, vazgec }) { DockPanel.SetDock(d, Dock.Right); alt.Children.Add(d); }
        alt.Children.Add(herGun);

        var ic = new StackPanel(); ic.Children.Add(yaziYeri); ic.Children.Add(sira); ic.Children.Add(alt);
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

    internal string Zaman
    {
        get { string s = string.Concat(Enumerable.Range(1, 7).Where(i => gunler[i - 1].IsChecked == true)); return s == "" || s.Length == 7 ? "hergun" : "h" + s; }
    }

    internal bool Yaziyor { get { return IsKeyboardFocusWithin; } }
    internal void Odaklan() { yazi.Focus(); yazi.CaretIndex = yazi.Text.Length; BringIntoView(); }

    void Guncelle()
    {
        ipucu.Visibility = yazi.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        herGun.Tag = Zaman == "hergun" ? "secili" : null;
        tamam.IsEnabled = yazi.Text.Trim().Length > 0;
        tamam.Tag = tamam.IsEnabled ? "secili" : null;
    }

    void Tamamla() { if (yazi.Text.Trim().Length > 0) kaydet(yazi.Text, Zaman); }
}
