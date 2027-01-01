// Tiktik'in kıyafetleri. Gövde 16x10 piksel, başının üstü y=0, gözleri x=4 ve x=11, y=2-3.
// Yeni kıyafet: aşağıya bir satır ekle (ad, sol x, üst y, satırlar). "." boş, harfler Renkler'de.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

public class Kiyafet
{
    public string Ad; public int X, Y; public string[] Satirlar;
    public int KulakBoyu = 1; // kulaklı Tiktik'in kulağı bu kıyafetle kaç piksel uzun; 0 ise görünmez
    public int Bitki;         // bahçede kaç bitki olunca açılır; 0 ise hep açık
    Kiyafet(string ad, int x, int y, params string[] s) { Ad = ad; X = x; Y = y; Satirlar = s; }

    static readonly Dictionary<char, string> Renkler = new Dictionary<char, string>
    {
        {'K',"#C8443C"},{'B',"#F7F4EC"},{'S',"#262624"},{'Y',"#E9B949"},{'M',"#5B8DB8"},{'C',"#A9D3E5"},{'G',"#6A9A5B"},
        {'P',"#E39AB0"},{'L',"#8A6FB0"},{'N',"#8B5E3C"},{'A',"#C79A63"},{'T',"#A8A59B"},{'D',"#54627A"},{'V',"#5A4798"},
        {'O',"#E58B3A"},{'U',"#C76B28"},{'H',"#E8CF8A"},{'J',"#C9708F"},
    };

    public static readonly Kiyafet[] Hepsi =
    {
        new Kiyafet("Noel şapkası", 2, -5,
            ".....KKKK...",
            "....KKKKKKK.",
            "...KKKKKK.BB",
            "..KKKKKKK.BB",
            ".BBBBBBBBBB.") { KulakBoyu = 3 },
        new Kiyafet("Parti şapkası", 5, -6,
            "..YY..",
            "..MM..",
            "..PP..",
            ".MMMM.",
            ".PPPP.",
            "MMMMMM") { KulakBoyu = 2 },
        new Kiyafet("Taç", 4, -4,
            "Y..YY..Y",
            "YY.YY.YY",
            "YYKYYMYY",
            "YYYYYYYY") { KulakBoyu = 2 },
        new Kiyafet("Sihirbaz şapkası", 2, -6,
            "......LL....",
            ".....LLL....",
            "....LYLL....",
            "....LLLLL...",
            "...LLLYLL...",
            ".LLLLLLLLLL.") { KulakBoyu = 3 },
        new Kiyafet("Kovboy şapkası", 1, -4,
            "....NN..NN....",
            "....NNNNNN....",
            "N...AAAAAA...N",
            "NNNNNNNNNNNNNN") { KulakBoyu = 3 },
        new Kiyafet("Aşçı şapkası", 4, -5,
            ".BBB.BB.",
            "BBBBBBBB",
            "BBBBBBBB",
            ".BBBBBB.",
            ".TTTTTT.") { KulakBoyu = 2 },
        new Kiyafet("Bere", 3, -5,
            "....BB....",
            "....BB....",
            "..MMMMMM..",
            ".MMCMMCMM.",
            ".BBBBBBBB.") { KulakBoyu = 2 },
        new Kiyafet("Kulaklık", 1, -2,
            "...TTTTTTTT...",
            "..T........T..",
            ".T..........T.",
            "MM..........MM",
            "MM..........MM",
            "MM..........MM"),
        new Kiyafet("Güneş gözlüğü", 2, 1,
            ".SSSSSSSSSS.",
            ".SCSS..SCSS.",
            ".SSSS..SSSS.",
            "..SS....SS.."),
        new Kiyafet("Çiçek", 9, -4,
            ".P.P.",
            "PPYPP",
            ".PPP.",
            "..G.."),
        new Kiyafet("Filiz", 5, -4,
            "GG..GG",
            ".GGGG.",
            "..GG..",
            "..GG..") { KulakBoyu = 2 },
        new Kiyafet("Mezuniyet kepi", 2, -4,
            ".....DD.....",
            "..DDDDDDDD..",
            "DDDDDDDDDDDD",
            "..DDDDDDDD.Y") { KulakBoyu = 4 },
        new Kiyafet("Tavşan kulakları", 4, -5,
            ".BB..BB.",
            ".BP..PB.",
            ".BP..PB.",
            ".BP..PB.",
            ".BB..BB.") { KulakBoyu = 0 },

        // Bahçeyle açılanlar: Bitki, toplam kaç bitki olunca açıldığıdır; azdan çoğa sıralı dururlar
        new Kiyafet("Uğur böceği", 3, -6,
            "..T....T..",
            "...SSSS...",
            "..KKSSKK..",
            ".KKKSSKKK.",
            "KKSKSSKSKK",
            "KKKKSSKKKK") { KulakBoyu = 2, Bitki = 3 },
        new Kiyafet("Mantar şapkası", 2, -6,
            "....KKKK....",
            "..KKBBKKKK..",
            ".KKKBBKKBKK.",
            "KBKKKKKKKKKK",
            "KKKKKBBKKKBK",
            "...BBBBBB...") { KulakBoyu = 1, Bitki = 7 },
        new Kiyafet("Hasır şapka", 0, -4,
            "....HHHHHHHH....",
            "....HAHHHHAH....",
            "....GGGGGPYP....",
            "HHAHHHAHHAHHHAHH") { KulakBoyu = 3, Bitki = 14 },
        new Kiyafet("Arı", 1, -6,
            "....T....T....",
            ".....T..T.....",
            ".CC.YYYYYY.CC.",
            "CCCSSSSSSSSCCC",
            ".CCYYYYYYYYCC.",
            "...SSSSSSSS...") { KulakBoyu = 2, Bitki = 21 },
        new Kiyafet("Papatya tacı", 2, -3,
            ".B...PP...B.",
            "BYBGPYYPGBYB",
            "GBGGGPPGGGBG") { KulakBoyu = 0, Bitki = 30 },
        new Kiyafet("Kuş yuvası", 3, -6,
            "...MMM....",
            "...MMSMO..",
            "..BMMMM.B.",
            "NANNANNANN",
            ".NNANNANN.",
            "..NNNNNN..") { KulakBoyu = 2, Bitki = 45 },
        new Kiyafet("Balkabağı", 3, -6,
            ".....GG...",
            "....GG....",
            ".OOUOOUOO.",
            "OOUOOOOUOO",
            "OOUOOOOUOO",
            ".OOUOOUOO.") { KulakBoyu = 2, Bitki = 60 },
        new Kiyafet("Kiraz ağacı", 2, -6,
            "...PPPPPP...",
            ".PPBPPPPJPP.",
            "PPPPPPBPPPPP",
            "PJPPPPPPPBPP",
            ".PPJPNNPPJP.",
            "....NNNN....") { KulakBoyu = 1, Bitki = 90 },
    };

    static readonly Kiyafet Bos = new Kiyafet("yok", 0, 0);
    static readonly string[] Ingilizce = { "Santa hat", "Party hat", "Crown", "Wizard hat", "Cowboy hat", "Chef hat", "Beanie", "Headphones", "Sunglasses", "Flower", "Sprout", "Graduation cap", "Bunny ears",
        "Ladybug", "Mushroom hat", "Straw hat", "Bee", "Daisy crown", "Bird nest", "Pumpkin", "Cherry tree" }; // Hepsi ile aynı sırada
    public string Gorunen { get { int i = Array.IndexOf(Hepsi, this); return i < 0 ? Dil.T("Kıyafetsiz", "No outfit") : Dil.T(Ad, Ingilizce[i]); } }

    /// Kullanıcının gardıroptan seçtiği, seçmediyse o günün sürprizi.
    public static Kiyafet Giyilen(Ayar a, DateTime gun, Bahce bahce = null)
    {
        if (a.kiyafet == "yok") return Bos;
        return Hepsi.FirstOrDefault(k => k.Ad == a.kiyafet) ?? Sec(gun, bahce);
    }

    static Kiyafet Bul(string ad) { return Hepsi.First(k => k.Ad == ad); }

    static Kiyafet Cek(DateTime gun, int kay, int bitki)
    {
        if (gun.Month == 12 && gun.Day == 31) return Bul("Noel şapkası");
        if (gun.Month == 1 && gun.Day == 1) return Bul("Parti şapkası");
        var havuz = Hepsi.Where(k => k.Bitki <= bitki && k.Ad != "Güneş gözlüğü" && (gun.Month == 12 || k.Ad != "Noel şapkası")).ToList(); // gözlüğü yalnız seçen takar
        int d = (int)(gun.Date - new DateTime(2026, 1, 1)).TotalDays;
        int n = havuz.Count, tur = (int)Math.Floor(d / (double)n);
        var r = new Random(tur * 7919 + 17);   // her turda hepsi birer kez, sırası karışık
        for (int i = n - 1; i > 0; i--) { int j = r.Next(i + 1); var t = havuz[i]; havuz[i] = havuz[j]; havuz[j] = t; }
        return havuz[(d - tur * n + kay) % n];
    }

    /// O günün kıyafeti: aynı gün hep aynı, komşu günlerde farklı. Bahçeyle açılan kostüm ertesi günden sonra sürprize katılır.
    public static Kiyafet Sec(DateTime gun, Bahce bahce = null)
    {
        int bitki = bahce == null ? 0 : bahce.Sayi(gun), dunku = bahce == null ? 0 : bahce.Sayi(gun.AddDays(-1));
        var k = Cek(gun, 0, bitki);
        if (gun.Day == 31 && gun.Month == 12 || gun.Day == 1 && gun.Month == 1) return k;
        for (int i = 1; i < 4 && (k == Cek(gun.AddDays(-1), 0, dunku) || k == Cek(gun.AddDays(1), 0, bitki)); i++) k = Cek(gun, i, bitki);
        return k;
    }

    /// Kulaklı Tiktik lila olabildiği için mor kumaş onda daha koyudur.
    public void Giydir(Canvas c, bool koyuMor)
    {
        c.Children.Clear();
        Ekle(c, X, Y, koyuMor ? Satirlar.Select(s => s.Replace('L', 'V')).ToArray() : Satirlar);
    }

    /// Harflerle yazılmış piksel resmini verilen yere çizer.
    public static void Ekle(Canvas c, int solX, int ustY, params string[] satirlar)
    {
        for (int y = 0; y < satirlar.Length; y++)
            for (int x = 0; x < satirlar[y].Length; )
            {
                char h = satirlar[y][x];
                int son = x;
                while (son < satirlar[y].Length && satirlar[y][son] == h) son++;
                if (h != '.')
                {
                    var p = new Rectangle { Width = son - x, Height = 1, Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Renkler[h])) };
                    Canvas.SetLeft(p, solX + x); Canvas.SetTop(p, ustY + y);
                    c.Children.Add(p);
                }
                x = son;
            }
    }
}
