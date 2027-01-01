// Bahçeyle açılan kostümler: yeni kostüm açılınca Tiktik onu giyip sevinir, üstünde "Giy" ve "Sonra" düğmeli balon açılır.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

public partial class Widget
{
    int sonBitki = -1;

    /// Bitki sayısı değişince ve açılışta: söylenmemiş kostüm varsa Tiktik'e verir.
    void KostumBak()
    {
        if (dosyaBozuk) return;
        int n = bahce.Sayi();
        if (tiktik != null) tiktik.KostumGetir(Kiyafet.Hepsi.Where(k => k.Bitki > ayar.kostumBitki && k.Bitki <= n).ToList());
        if (n == sonBitki) return;
        sonBitki = n;
        if (gardirop != null) gardirop.Ciz();
    }

    /// Söylenen kostüm, tik geri alınsa da açık kalır.
    internal bool KostumAcik(Kiyafet k) { return k.Bitki <= Math.Max(ayar.kostumBitki, bahce.Sayi()); }
    internal void KostumSoylendi(Kiyafet k) { ayar.kostumBitki = Math.Max(ayar.kostumBitki, k.Bitki); AyarKaydet(); }

    internal void KostumGiy(Kiyafet k)
    {
        ayar.kiyafet = k.Ad;
        TiktikGorunusu();
        if (gardirop != null) gardirop.Ciz();
    }
}

public partial class Tiktik
{
    List<Kiyafet> yeniKostum = new List<Kiyafet>();
    bool kostumSoylendi; double kostumKalan;    // başındayken geçen süre biter, balon kalkar; kostüm gardıropta durur
    Kiyafet denenen;                            // haber verirken üstündeki; seçili kıyafet değişmez
    Window kostumBalonu;

    bool BalonluHal { get { return Caliyor || hal == Hal.Kostum; } }

    internal void KostumGetir(List<Kiyafet> l)
    {
        if (kostumSoylendi) return;
        yeniKostum = l; kostumKalan = 90;
    }

    /// İşi bitince yeni kostümünü gösterir. Odak sayacı açıkken ve tam ekranda bekler.
    bool KostumeGec()
    {
        if (yeniKostum.Count == 0 || !yerde || odak != Asama.Yok || Widget.TamEkranVar() || ((UIElement)pencere.Content).Visibility != Visibility.Visible) return false;
        kapaliAn = -1; bakisAn = -9;
        UstteYap(true);
        Basla(Hal.Kostum, 1e9);
        denenen = yeniKostum.Last();
        Giyin();
        if (!kostumSoylendi) { kostumSoylendi = true; Patlat(16, null); widget.KostumSoylendi(denenen); }
        balonYazi.Visibility = Visibility.Collapsed;
        KostumBalonAc();
        return true;
    }

    void KostumBekle(double dt)
    {
        if (BosSaniye() < 20) kostumKalan -= dt;
        if (kostumKalan <= 0) { KostumBitti(null); return; }
        if (kostumBalonu == null) KostumBalonAc();
    }

    void KostumBitti(Action is_, bool sevin = false)
    {
        if (is_ != null) is_();
        yeniKostum.Clear(); kostumSoylendi = false;
        if (hal == Hal.Kostum) Basla(sevin ? Hal.Sevil : Hal.Dur, sevin ? 2.4 : 2);
    }

    /// Kostüm halinden çıkınca: balonu kapanır, kendi kıyafetine döner.
    void KostumdenCik()
    {
        denenen = null;
        KostumBalonKapat();
        Giyin();
        if (hal == Hal.Tutulu) return;
        if (hal != Hal.Havada && !Caliyor) UstteYap(false);
        if (!Caliyor && (yaziBitis > 0 || OdakYaz())) balonYazi.Visibility = Visibility.Visible;
    }

    internal void KostumBalonKapat() { if (kostumBalonu == null) return; var b = kostumBalonu; kostumBalonu = null; b.Close(); }

    void KostumBalonAc()
    {
        if (kostumBalonu != null || denenen == null || ((UIElement)pencere.Content).Visibility != Visibility.Visible) return;
        var k = denenen; int n = yeniKostum.Count;
        var sonra = ZilDugme(Dil.T("Sonra", "Later"), false, delegate { KostumBitti(null); });
        if (n == 1) kostumBalonu = BalonAc(Dil.T("Yeni kostüm!", "New outfit!"), k.Gorunen, null, ZilDugme(Dil.T("Giy", "Wear it"), true, delegate { KostumBitti(delegate { widget.KostumGiy(k); }, true); }), sonra);
        else kostumBalonu = BalonAc(n + Dil.T(" yeni kostüm!", " new outfits!"), Dil.T("Gardırobunda duruyor", "They are in your wardrobe"), null, ZilDugme(Dil.T("Gardırobu aç", "Open wardrobe"), true, delegate { KostumBitti(widget.GardiropAc); }), sonra);
    }

    void KostumPoz(double t, ref double solY, ref double sagY, ref double kaydir, ref double gozX)
    {
        if (t % 7 < 1.8) { solY = sagY = 1; kaydir = (int)(t / 0.3) % 2 == 0 ? 0 : -B; }
        Smg f = Fare(); gozX = (f.x / olcek - x) * yon < -40 ? -1 : 1;
    }
}
