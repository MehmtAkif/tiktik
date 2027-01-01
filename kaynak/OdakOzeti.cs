// Odak penceresinin hafta sayfası: yedi günün sütunları, toplam ve eski haftalar. Ana sayfadaki "Bu hafta ..." düğmesinden açılır.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

public partial class OdakPenceresi
{
    const int SutunBoyu = 130;
    DateTime? hafta;        // açık haftanın pazartesisi; boşsa ana sayfa
    Button geri;

    static DateTime Pazartesi(DateTime g) { return g.Date.AddDays(1 - Widget.HaftaGunu(g)); }
    void Sayfa(DateTime? h) { hafta = h; Ciz(); }

    /// "5 saat 50 dk"
    internal static string Kisa(int dk)
    {
        string d = dk % 60 + Dil.T(" dk", " min");
        return dk < 60 ? d : dk / 60 + Dil.T(" saat", " h") + (dk % 60 > 0 ? " " + d : "");
    }

    /// "5 saat 50 dakika"
    internal static string Uzun(int dk)
    {
        string d = dk % 60 + Dil.T(" dakika", dk % 60 == 1 ? " minute" : " minutes");
        return dk < 60 ? d : dk / 60 + Dil.T(" saat", dk / 60 == 1 ? " hour" : " hours") + (dk % 60 > 0 ? " " + d : "");
    }

    static string TurYazisi(int tur) { return tur + Dil.T(" tur", tur == 1 ? " round" : " rounds"); }

    void BaslikKur()
    {
        geri = Dugme("‹", "SadeDugme", delegate { Sayfa(null); });
        geri.FontSize = 20; geri.Padding = new Thickness(9, 0, 9, 4); geri.Margin = new Thickness(-9, -6, 0, -6); // başlığın yerini değiştirmesin
        geri.HorizontalAlignment = HorizontalAlignment.Left; geri.VerticalAlignment = VerticalAlignment.Center;
        ((Grid)pencere.FindName("Baslik")).Children.Add(geri);
    }

    /// Hiç kaydı olmayana görünmez.
    void OzetDugmesi()
    {
        if (!widget.OdakKaydi.Ilk.HasValue) return;
        DateTime p = Pazartesi(Widget.Bugun());
        int dk = widget.OdakKaydi.Hafta(p)[1];
        var yazi = Widget.Yazi(dk > 0 ? Dil.T("Bu hafta ", "This week ") + Kisa(dk) : Dil.T("Haftalık özet", "Weekly summary"), 12.5, "Soluk", new Thickness(0));
        var ok = new System.Windows.Documents.Run("  ›") { FontWeight = FontWeights.SemiBold };
        ok.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Vurgu");
        string ad_ = yazi.Text; yazi.Inlines.Add(ok);
        var d = Dugme("", "Cip", delegate { Sayfa(p); });
        d.Content = yazi; d.HorizontalAlignment = HorizontalAlignment.Center; d.Margin = new Thickness(0, 11, 0, 0); d.Padding = new Thickness(13, 4, 12, 6);
        AutomationProperties.SetName(d, ad_);
        d.ToolTip = Dil.T("Haftanı gör", "See your week");
        icerik.Children.Add(d);
    }

    void HaftaSayfasi()
    {
        DateTime p = hafta.Value, bugun = Widget.Bugun(), bu = Pazartesi(bugun);
        int kac = (int)Math.Round((bu - p).TotalDays / 7);
        ad.Text = kac == 0 ? Dil.T("Bu hafta", "This week") : kac == 1 ? Dil.T("Geçen hafta", "Last week") : Dil.T(kac + " hafta önce", kac + " weeks ago");
        var gun = Enumerable.Range(0, 7).Select(i => widget.OdakKaydi.Al(p.AddDays(i))).ToArray();
        var top = widget.OdakKaydi.Hafta(p);

        var bilgi = new List<string>();
        if (top[0] > 0) bilgi.Add(TurYazisi(top[0]));
        int bugunDk = widget.OdakKaydi.Al(bugun)[1];
        if (kac == 0 && bugunDk > 0) bilgi.Add(Dil.T("bugün ", "today ") + Uzun(bugunDk));
        string altYazi = top[1] == 0 ? Dil.T("Odak kaydı yok", "No focus time") : bilgi.Count == 0 ? " " : string.Join(", ", bilgi);
        altYazi = char.ToUpper(altYazi[0], Dil.Kultur) + altYazi.Substring(1);

        var buyuk = Orta(Kisa(top[1]), 38, "Yazi", 12); buyuk.FontFamily = new FontFamily("Georgia");
        var alt = Orta(altYazi, 12.5, "Soluk", 4);
        icerik.Children.Add(buyuk); icerik.Children.Add(alt);

        int enCok = Math.Max(1, gun.Max(g => g[1]));
        var sutunlar = new UniformGrid { Columns = 7, Margin = new Thickness(8, 20, 8, 0) };
        for (int i = 0; i < 7; i++)
        {
            DateTime g = p.AddDays(i); int tur = gun[i][0], dk = gun[i][1];
            bool buGun = g == bugun;
            var cubuk = new Border { Width = 16, CornerRadius = new CornerRadius(4, 4, 0, 0), Height = dk == 0 ? 0 : Math.Max(4, Math.Round((double)dk / enCok * SutunBoyu)), VerticalAlignment = VerticalAlignment.Bottom };
            cubuk.SetResourceReference(Border.BackgroundProperty, "Vurgu");
            double sonuk = buGun ? 1 : 0.45; cubuk.Opacity = sonuk;
            var yer = new Border { Height = SutunBoyu + 1, BorderThickness = new Thickness(0, 0, 0, 1), Child = cubuk };
            yer.SetResourceReference(Border.BorderBrushProperty, "Kutu");
            var ad_ = Widget.Yazi(Dil.IkiHarf(i + 1), 12, buGun ? "Yazi" : "Soluk", new Thickness(0, 5, 0, 0));
            ad_.TextAlignment = TextAlignment.Center; if (buGun) ad_.FontWeight = FontWeights.SemiBold;
            var s = new StackPanel { Background = Brushes.Transparent }; s.Children.Add(yer); s.Children.Add(ad_);
            string gunAdi = Dil.GunAdi(g), gunYazi = gunAdi + (tur > 0 ? ", " + TurYazisi(tur) : "");
            AutomationProperties.SetName(s, gunAdi + ": " + Kisa(dk) + (tur > 0 ? ", " + TurYazisi(tur) : ""));
            if (g <= bugun)
            {
                // Üstüne gelinen günün süresi yukarıda yazar
                s.MouseEnter += delegate { buyuk.Text = Kisa(dk); alt.Text = gunYazi; cubuk.Opacity = buGun ? 1 : 0.8; };
                s.MouseLeave += delegate { buyuk.Text = Kisa(top[1]); alt.Text = altYazi; cubuk.Opacity = sonuk; };
            }
            sutunlar.Children.Add(s);
        }
        icerik.Children.Add(sutunlar);

        var alan = new DockPanel { Margin = new Thickness(8, 16, 8, 2) };
        var once = HaftaOku("‹", Dil.T("Önceki hafta", "Previous week"), p.AddDays(-7), p > Pazartesi(widget.OdakKaydi.Ilk ?? bugun));
        var sonra = HaftaOku("›", Dil.T("Sonraki hafta", "Next week"), p.AddDays(7), kac > 0);
        DockPanel.SetDock(once, Dock.Left); DockPanel.SetDock(sonra, Dock.Right);
        var tarih = Orta(Dil.Aralik(p, p.AddDays(6)), 12.5, "Soluk", 0); tarih.VerticalAlignment = VerticalAlignment.Center;
        alan.Children.Add(once); alan.Children.Add(sonra); alan.Children.Add(tarih);
        icerik.Children.Add(alan);
    }

    Button HaftaOku(string yazi, string aciklama, DateTime hedef, bool acik)
    {
        var d = Yuvarlak(yazi, aciklama, delegate { Sayfa(hedef); });
        d.ToolTip = aciklama; d.IsEnabled = acik; d.Opacity = acik ? 1 : 0.4;
        return d;
    }
}
