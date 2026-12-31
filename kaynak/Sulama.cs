// Günün bitkisi büyüyünce Tiktik onu masaüstünde sular: bitki topraktan çıkar, sulanır, büyür ve toprağa geri çekilir.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public partial class Tiktik
{
    const double SulaBasi = 0.4, BuyumeAn = 1.9, CekilmeAn = 3.2, SulaSonu = 3.7; // saniye

    bool sulanacak; double sulamaAn;    // tik atıldığı an; bir dakika içinde fırsat çıkmazsa vazgeçer
    DateTime sulamaGunu; int sulamaOnce, sulamaSonra;
    readonly Canvas bitkiKap = new Canvas { Height = 12 * B, Width = 12 * B, ClipToBounds = true, IsHitTestVisible = false, Visibility = Visibility.Hidden, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    readonly Image bitki = new Image { Stretch = Stretch.Fill }, toprak = new Image { Stretch = Stretch.Fill, Width = 8 * B, Height = 2 * B, IsHitTestVisible = false, Visibility = Visibility.Hidden, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    int bitkiAsama = -1; DateTime bitkiGunu;

    /// İşe tik atılınca. Bitki büyüdüyse sevindikten sonra sular; odakta çalışırken ya da balondayken sulamaz.
    public void Kutla(bool hepsi, DateTime gun, int once, int sonra)
    {
        bool buyudu = sonra > once && odak != Asama.Calisma && hal != Hal.Balon;
        if (hal == Hal.Sula) // sulamayı bölme: yeni büyüme aynı sulamaya eklenir
        {
            Patlat(14, null);
            if (hepsi) Soyle(Dil.T("Hepsi bitti!", "All done!"), 4);
            if (!buyudu) return;
            sulamaSonra = sonra;
            if (!sulanacak) { sulamaOnce = once; sulanacak = true; sulamaAn = An(); gecen = SulaBasi; kare = -1; }
            return;
        }
        if (buyudu)
        {
            if (!sulanacak || sulamaGunu != gun) sulamaOnce = once;
            sulanacak = true; sulamaAn = An(); sulamaGunu = gun; sulamaSonra = sonra;
        }
        Kutla(hepsi);
        if (buyudu && hal == Hal.Kutla && ustunde.Tur != 1) sure = Math.Min(sure, 1.6); // panelin üstündeyse kapanmasını bekler
    }

    /// Bekleyen sulama varsa bitkiye yer olan yana döner. Simge dardır, önce yere iner.
    bool SulamayaGec()
    {
        if (!sulanacak || !yerde) return false;
        if (An() - sulamaAn > 60 || odak == Asama.Calisma) { sulanacak = false; return false; }
        if (ustunde.Tur == 2)
        {
            if (!widget.Dolassin) { sulanacak = false; return false; }
            SimgedenIn();
            return true;
        }
        if (!BitkiyeYer(yon)) { if (BitkiyeYer(-yon)) yon = -yon; else { sulanacak = false; return false; } }
        Basla(Hal.Sula, SulaSonu);
        return true;
    }

    bool BitkiyeYer(int y)
    {
        double sol = ustunde.Tur == 0 ? alan.Left : ustunde.X1 - 18, sag = ustunde.X2 + 18, orta = x + y * 17 * B;
        return orta - 6 * B >= sol && orta + 6 * B <= sag;
    }

    void SulaPoz(double t, ref string e, ref double kaydir, ref double kolY, ref double gozY)
    {
        if (t >= SulaBasi && t < BuyumeAn) { e = (int)(t / 0.15) % 2 == 0 ? "sula1" : "sula2"; gozY = 3; }
        else if (t >= BuyumeAn && t < CekilmeAn)
        {
            kolY = 1;
            if (sulamaSonra == 3) kaydir = -Math.Abs(Math.Sin((t - BuyumeAn) * 7)) * 6;
        }
        if (t >= BuyumeAn && kare < 0)
        {
            kare = 0; sulanacak = false;
            Patlat(8, "#F2C84B", 17 * B, -10 * B);
            if (sulamaSonra == 3) Patlat(14, null);
        }
        bool eski = t < BuyumeAn || t < BuyumeAn + 0.3 && (int)((t - BuyumeAn) / 0.1) % 2 == 1; // büyürken iki kez göz kırpar
        BitkiKoy(eski ? sulamaOnce : sulamaSonra, t < CekilmeAn ? t / SulaBasi : 1 - (t - CekilmeAn) / 0.4);
    }

    /// cik: 0 toprağın altında, 1 bütünüyle dışarıda.
    void BitkiKoy(int asama, double cik)
    {
        int orta = yon > 0 ? 16 : -17; // Tiktik'ten uzaklığı, piksel karesi olarak
        if (toprak.Source == null) toprak.Source = BahceResmi.Parca(".tnnttt.", "ttttttnt");
        if (asama != bitkiAsama || bitkiGunu != sulamaGunu)
        {
            bitkiAsama = asama; bitkiGunu = sulamaGunu;
            var r = asama == 0 ? null : BahceResmi.Parca(BahceResmi.Bitki(sulamaGunu, asama));
            bitki.Source = r;
            if (r != null) { bitki.Width = r.PixelWidth * B; bitki.Height = r.PixelHeight * B; Canvas.SetLeft(bitki, (6 - r.PixelWidth / 2) * B); }
        }
        toprak.Margin = new Thickness(AyakX + (orta - 4) * B, AyakY - 2 * B, 0, 0);
        bitkiKap.Margin = new Thickness(AyakX + (orta - 6) * B, AyakY - 14 * B, 0, 0);
        if (bitki.Source != null)
        {
            double boy = bitki.Height / B;
            Canvas.SetTop(bitki, (12 - Math.Round(boy * Math.Max(0, Math.Min(cik, 1)))) * B); // kap toprağın üstünde biter, altı görünmez
        }
        toprak.Visibility = bitkiKap.Visibility = Visibility.Visible;
    }

    void BitkiGizle() { if (toprak.Visibility == Visibility.Visible) toprak.Visibility = bitkiKap.Visibility = Visibility.Hidden; }
}
