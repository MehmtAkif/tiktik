// Odak sayacı: Tiktik masasına oturup deftere yazar, süre üstünde görünür. Süre bitince haber verir, molada çay içer ve top oynar.
using System;
using System.IO;
using System.Media;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

public partial class Tiktik
{
    internal enum Asama { Yok, Calisma, Mola, Bekleme } // Bekleme: mola bitti, tıklanınca yeniden başlar

    internal const int TurSayisi = 4;   // bu kadar turda bir uzun mola

    Asama odak; DateTime odakBitis;
    int odakSure;                       // süren aşamanın dakikası
    TimeSpan? durakKalan;               // ara verildiyse kalan süre
    int tur; DateTime turAn;            // uzun moladan beri biten turlar
    double haberBitis;                  // bu ana kadar pencerelerin önünde durur
    bool sesVerildi;
    readonly DispatcherTimer odakSaat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

    internal Asama Odak { get { return odak; } }
    internal int Tur { get { return tur; } }
    internal bool OdakDurdu { get { return durakKalan.HasValue; } }
    internal int OdakKalan { get { return Math.Max(0, (int)Math.Ceiling((durakKalan ?? odakBitis - Simdi()).TotalSeconds)); } }
    bool Calisiyor { get { return odak == Asama.Calisma && !OdakDurdu; } }
    static int Dakika(int dk) { return Math.Max(1, Math.Min(dk, 180)); }

    public void OdakBaslat()
    {
        if (tur >= TurSayisi || odak == Asama.Yok && Simdi() - turAn > TimeSpan.FromHours(1)) tur = 0;
        AsamaKur(Asama.Calisma, widget.Ayar.odakDk);
        Soyle(Dil.T("Kolay gelsin!", "Good luck!"), 2.5);
        OdagaGec();
    }

    /// Ara verir ya da kaldığı yerden sürdürür. Aradayken Tiktik masasından kalkar.
    public void OdakDuraklat()
    {
        if (odak != Asama.Calisma || !OdakDurdu && Simdi() >= odakBitis) return;
        if (OdakDurdu) { odakBitis = Simdi() + durakKalan.Value; durakKalan = null; OdagaGec(); }
        else { durakKalan = odakBitis - Simdi(); if (hal == Hal.Odak) Basla(Hal.Dur, 2); }
        OdakYaz();
        widget.OdakDegisti();
    }

    /// Yarıda bırakılan turun çalışılan dakikaları da kayda geçer.
    public void OdakBirak()
    {
        int dk = odak == Asama.Calisma ? (odakSure * 60 - OdakKalan) / 60 : 0;
        if (dk > 0) widget.OdakKaydi.Ekle(Widget.Bugun(), 0, dk);
        tur = 0;
        OdakKapat();
    }

    void OdakKapat()
    {
        odak = Asama.Yok; durakKalan = null; yaziBitis = 0; balonYazi.Visibility = Visibility.Collapsed;
        if (hal == Hal.Odak || hal == Hal.Cay || hal == Hal.Top) Basla(Hal.Dur, 2);
        widget.OdakDegisti();
    }

    void AsamaKur(Asama a, int dk)
    {
        odak = a; odakSure = Dakika(dk); odakBitis = Simdi().AddMinutes(odakSure); durakKalan = null; sesVerildi = false; yaziBitis = 0;
        odakSaat.Start();
        OdakYaz();
        widget.OdakDegisti();
    }

    /// Masasını kurar; simgenin üstündeyse önce yere iner. Tutulurken ya da havadayken bekler, inince yeniden çağrılır.
    bool OdagaGec()
    {
        if (!Calisiyor || !yerde) return false; // hal'e bakma: indiği an hâlâ Havada'dır
        if (ustunde.Tur == 2 && widget.Dolassin)
        {
            SimgedenIn();
            return true;
        }
        if (ustunde.Tur != 2) x = Sinirla(x, ustunde.X1 + 14, ustunde.X2 - 14); // masa kenardan taşmasın
        yon = 1;
        Basla(Hal.Odak, 1e9);
        return true;
    }

    void SimgedenIn()
    {
        kenardanIn = true;
        YuruyeBasla(x - alan.Left < 120 ? x + 400 : alan.Right - x < 120 ? x - 400 : zar.Next(2) == 0 ? x - 400 : x + 400);
    }

    /// Saniyede bir, yalnız odak açıkken.
    void OdakAdim()
    {
        double an = An();
        if (haberBitis > 0 && an > haberBitis)
        {
            haberBitis = 0;
            if (hal != Hal.Tutulu && hal != Hal.Havada && !yilbasi.IsEnabled && zilBas == null) UstteYap(false);
        }
        if (odak == Asama.Yok) { if (haberBitis <= 0) odakSaat.Stop(); return; }
        if (OdakDurdu) return;
        if (Simdi() < odakBitis) { if (kapaliAn < 0) OdakYaz(); return; }
        if (odak == Asama.Bekleme) { OdakKapat(); return; }

        if (!sesVerildi) { sesVerildi = true; OdakYaz(); if (widget.Ayar.odakSes && !DenemeGorunur) Zil.Cal(); }
        if (Widget.TamEkranVar()) return; // tam ekrandan çıkınca haber verir, mola o zaman başlar
        if (odak == Asama.Calisma)
        {
            widget.OdakKaydi.Ekle(Widget.Bugun(), 1, odakSure);
            tur++; turAn = Simdi();
            bool uzun = tur >= TurSayisi;
            AsamaKur(Asama.Mola, uzun ? widget.Ayar.uzunMolaDk : widget.Ayar.molaDk);
            Haber(uzun ? Dil.T("Uzun mola zamanı!", "Time for a long break!") : Dil.T("Mola zamanı!", "Break time!"), 8);
        }
        else
        {
            turAn = Simdi();
            AsamaKur(Asama.Bekleme, 1);
            Haber(Dil.T("Mola bitti!\nDevam için bana tıkla", "Break is over!\nClick me to go on"), 60);
        }
    }

    void Haber(string s, double sn)
    {
        haberBitis = An() + 10;
        UstteYap(true); bakisAn = -9;
        Soyle(s, sn);
        if (hal != Hal.Tutulu && hal != Hal.Havada && hal != Hal.Balon) Basla(Hal.Kutla, 1.6);
    }

    /// Kalan süreyi balona yazar; o sırada bir şey söylüyorsa bekler. Yazacak süre yoksa false döner.
    bool OdakYaz()
    {
        if (odak != Asama.Calisma && odak != Asama.Mola) return false;
        if (yaziBitis > 0 || hal == Hal.Tutulu) return true;
        yazi.Text = (OdakDurdu ? Dil.T("Ara ", "Paused ") : "") + OdakPenceresi.SureYazisi(OdakKalan);
        yazi.FontSize = 16;
        balonYazi.Visibility = BalonluHal ? Visibility.Collapsed : Visibility.Visible;
        return true;
    }

    /// Odak penceresinin resmi: masada yazarken ya da çay içerken. oynat iki kare arasında geçer.
    internal Canvas OdakResmi(bool mola, out Action<bool> oynat)
    {
        Canvas c = new Canvas(), k = new Canvas(), e = new Canvas();
        var p = GovdeKur(c, k, e);
        Giydir(p, k, widget.Ayar, giydigi);
        EsyaCiz(e, mola ? "cay1" : "masa");
        if (mola) { p[4].Visibility = p[5].Visibility = Visibility.Hidden; Canvas.SetTop(p[7], 3); oynat = delegate(bool b) { EsyaCiz(e, b ? "cay2" : "cay1"); }; return c; }
        for (int i = 0; i < 4; i++) p[i].Visibility = Visibility.Hidden;
        Canvas.SetTop(p[4], 3); Canvas.SetTop(p[5], 3); Canvas.SetTop(p[6], 7); Canvas.SetTop(p[7], 7); Canvas.SetLeft(p[6], 1); Canvas.SetLeft(p[7], 12);
        oynat = delegate(bool b) { Canvas.SetLeft(p[7], b ? 11 : 12); Canvas.SetLeft(e.Children[e.Children.Count - 1], b ? -1 : 0); };
        return c;
    }

    /// Elindeki eşyanın kendi başına oynayan parçası (kalem, top).
    static void OynakParca(Canvas esya, int x, int y, params string[] satirlar)
    {
        var c = new Canvas();
        Kiyafet.Ekle(c, x, y, satirlar);
        esya.Children.Add(c);
    }

    void Oynat(double dx, double dy)
    {
        var c = esya.Children[esya.Children.Count - 1];
        Canvas.SetLeft(c, dx); Canvas.SetTop(c, dy);
    }

    /// Şapkasının en üst satırı; top başına değil şapkasına değsin.
    double BasUstu()
    {
        double u = -1;
        foreach (UIElement c in kiyafet.Children) { double t = Canvas.GetTop(c); if (t < u) u = t; }
        return u;
    }
}

/// Süre bitince çalan üç notalık yumuşak ses. Dosya kullanmaz, burada üretilir.
static class Zil
{
    static SoundPlayer calan;

    public static void Cal()
    {
        try { calan = new SoundPlayer(new MemoryStream(Uret())); calan.Play(); } catch { }
    }

    internal static byte[] Uret()
    {
        const int hz = 22050;
        double[] nota = { 659.25, 830.61, 987.77 };
        var ses = new short[(int)(hz * 1.3)];
        for (int i = 0; i < ses.Length; i++)
        {
            double top = 0;
            for (int n = 0; n < nota.Length; n++)
            {
                double t = (double)i / hz - n * 0.16;
                if (t > 0) top += Math.Sin(2 * Math.PI * nota[n] * t) * Math.Min(1, t / 0.01) * Math.Exp(-t * 5);
            }
            ses[i] = (short)(top * 0.12 * short.MaxValue * Math.Min(1, (ses.Length - i) / (hz * 0.05)));
        }
        var m = new MemoryStream();
        var y = new BinaryWriter(m);
        y.Write(Encoding.ASCII.GetBytes("RIFF")); y.Write(36 + ses.Length * 2); y.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        y.Write(16); y.Write((short)1); y.Write((short)1); y.Write(hz); y.Write(hz * 2); y.Write((short)2); y.Write((short)16);
        y.Write(Encoding.ASCII.GetBytes("data")); y.Write(ses.Length * 2);
        foreach (short s in ses) y.Write(s);
        return m.ToArray();
    }
}
