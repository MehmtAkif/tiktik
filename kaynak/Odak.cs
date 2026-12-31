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

    Asama odak; DateTime odakBitis;
    double haberBitis;                  // bu ana kadar pencerelerin önünde durur
    bool sesVerildi;
    readonly DispatcherTimer odakSaat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

    internal Asama Odak { get { return odak; } }
    static int Dakika(int dk) { return Math.Max(1, Math.Min(dk, 180)); }

    public void OdakBaslat()
    {
        AsamaKur(Asama.Calisma, widget.Ayar.odakDk);
        Soyle(Dil.T("Kolay gelsin!", "Good luck!"), 2.5);
        OdagaGec();
    }

    public void OdakBirak()
    {
        odak = Asama.Yok; yaziBitis = 0; balonYazi.Visibility = Visibility.Collapsed;
        if (hal == Hal.Odak || hal == Hal.Cay || hal == Hal.Top) Basla(Hal.Dur, 2);
    }

    void AsamaKur(Asama a, int dk)
    {
        odak = a; odakBitis = Simdi().AddMinutes(Dakika(dk)); sesVerildi = false; yaziBitis = 0;
        odakSaat.Start();
        OdakYaz();
    }

    /// Masasını kurar; simgenin üstündeyse önce yere iner. Tutulurken ya da havadayken bekler, inince yeniden çağrılır.
    bool OdagaGec()
    {
        if (odak != Asama.Calisma || !yerde) return false; // hal'e bakma: indiği an hâlâ Havada'dır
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
            if (hal != Hal.Tutulu && hal != Hal.Havada && !yilbasi.IsEnabled) UstteYap(false);
        }
        if (odak == Asama.Yok) { if (haberBitis <= 0) odakSaat.Stop(); return; }
        if (Simdi() < odakBitis) { if (kapaliAn < 0) OdakYaz(); return; }
        if (odak == Asama.Bekleme) { OdakBirak(); return; }

        if (!sesVerildi) { sesVerildi = true; OdakYaz(); if (widget.Ayar.odakSes && !DenemeGorunur) Zil.Cal(); }
        if (Widget.TamEkranVar()) return; // tam ekrandan çıkınca haber verir, mola o zaman başlar
        if (odak == Asama.Calisma)
        {
            AsamaKur(Asama.Mola, widget.Ayar.molaDk);
            Haber(Dil.T("Mola zamanı!", "Break time!"), 8);
        }
        else
        {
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
        int sn = Math.Max(0, (int)Math.Ceiling((odakBitis - Simdi()).TotalSeconds));
        yazi.Text = sn / 60 + ":" + (sn % 60).ToString("00");
        balonYazi.Visibility = Visibility.Visible;
        return true;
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
