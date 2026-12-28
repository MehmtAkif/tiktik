// Türkçe ve İngilizce yazılar. İki dil kodda yan yana durur: Dil.T("Bugün", "Today").
using System;
using System.Globalization;

public static class Dil
{
    static readonly CultureInfo Tr = new CultureInfo("tr-TR"), IngilizceK = new CultureInfo("en-US");

    public static bool En { get; private set; }
    public static CultureInfo Kultur { get { return En ? IngilizceK : Tr; } }

    /// "tr", "en" ya da "windows". Windows Türkçe değilse İngilizce açılır.
    public static void Kur(string secim)
    {
        En = secim == "en" || secim != "tr" && CultureInfo.InstalledUICulture.TwoLetterISOLanguageName != "tr" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr";
    }

    public static string T(string tr, string en) { return En ? en : tr; }

    public static string GunAy(DateTime g) { return g.ToString(En ? "MMMM d" : "d MMMM", Kultur); }
    public static string GunAdi(DateTime g) { return Kultur.TextInfo.ToTitleCase(g.ToString("dddd", Kultur)); }
    public static string TamGun(DateTime g) { return g.ToString(En ? "dddd, MMMM d" : "d MMMM dddd", Kultur); }

    /// "Her pazartesi", "Every Monday"
    public static string Her(DayOfWeek g)
    {
        string ad = Kultur.DateTimeFormat.GetDayName(g);
        return En ? "Every " + ad : "Her " + ad.ToLower(Tr);
    }

    /// "28 Aralık – 3 Ocak", "December 28 – January 3"
    public static string Aralik(DateTime a, DateTime b)
    {
        if (a.Month != b.Month) return GunAy(a) + " – " + GunAy(b);
        return En ? GunAy(a) + " – " + b.Day : a.Day + " – " + GunAy(b);
    }

    // ---------- yazılan işlerde aranan kelimeler: arayüz dilinden bağımsız, iki dilde de tanınır ----------

    static bool Var(CultureInfo k, string metin, string aranan) { return k.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0; }
    static bool Basi(CultureInfo k, string metin, string aranan) { return k.CompareInfo.IsPrefix(metin + " ", aranan + " ", CompareOptions.IgnoreCase); }

    public static bool SuIsi(string metin) { return Var(Tr, metin, "su iç") || Var(IngilizceK, metin, "drink water"); }
    public static bool CalismaIsi(string metin) { return Var(Tr, metin, "çalış") || Var(IngilizceK, metin, "study"); }

    /// Not "Sınav 30 Aralık", "Exam December 30" ya da "Exam 30 December" diye mi başlıyor?
    public static bool SinavNotu(string not, DateTime gun)
    {
        return not != null && (Basi(Tr, not, "Sınav " + gun.ToString("d MMMM", Tr))
            || Basi(IngilizceK, not, "Exam " + gun.ToString("MMMM d", IngilizceK)) || Basi(IngilizceK, not, "Exam " + gun.ToString("d MMMM", IngilizceK)));
    }
}
