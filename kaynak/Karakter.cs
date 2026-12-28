// Tiktik'in görünüşü: rengi ve kulakları. Gövdenin ölçüsü değişmediği için hareketler ve kıyafetler ortaktır.
public static partial class Karakter
{
    /// Ayarlardaki renkler: anahtar, renk kodu, Türkçe ad, İngilizce ad. İlki başlangıç rengidir.
    public static readonly string[][] Renkler =
    {
        new[] { "lila", "#A99BE0", "Lila", "Lilac" },
        new[] { "mavi", "#6FB3DD", "Gök mavisi", "Sky blue" },
        new[] { "turkuaz", "#3FB3B5", "Turkuaz", "Turquoise" },
        new[] { "nane", "#6CC09A", "Nane", "Mint" },
        new[] { "fistik", "#A9CC6B", "Fıstık", "Pistachio" },
        new[] { "limon", "#F0D35E", "Limon", "Lemon" },
        new[] { "pembe", "#F29CB7", "Şeker pembe", "Candy pink" },
        new[] { "kiraz", "#D65A5F", "Kiraz", "Cherry" },
    };

    /// İsteğe bağlı ikinci görünüş: bu işlevi dolduran ayrı bir dosya varsa ayarlarda seçilir.
    static partial void EskiBak(ref string renk);
    static string EskiRenk { get { string r = null; EskiBak(ref r); return r; } }
    public static bool EskiVar { get { return EskiRenk != null; } }

    public static bool Kulakli(Ayar a) { return !EskiVar || a.karakter == "kulakli"; }

    public static string Renk(Ayar a)
    {
        if (!Kulakli(a)) return EskiRenk;
        return Secili(a)[1];
    }

    public static string[] Secili(Ayar a)
    {
        foreach (var r in Renkler) if (r[0] == a.tiktikRengi) return r;
        return Renkler[0];
    }
}
