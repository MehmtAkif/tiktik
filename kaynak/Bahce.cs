// Bahçe: her günün bir bitkisi vardır; o gün iş bitirdikçe filiz, çiçek ve ağaç olur. Her ay ayrı bahçedir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

/// Günlerin kaydı (bahce.json). İş listeden silinse de o günün bitkisi kalır.
public class Bahce
{
    public class Gun { public int Biten, Toplam, Asama; } // aşama: 0 toprak, 1 filiz, 2 çiçek, 3 ağaç

    readonly string yol;
    readonly SortedDictionary<string, Gun> gunler = new SortedDictionary<string, Gun>(StringComparer.Ordinal);

    public Bahce(string klasor)
    {
        yol = Path.Combine(klasor, "bahce.json");
        if (!File.Exists(yol)) return;
        try
        {
            foreach (var k in new JavaScriptSerializer().Deserialize<Dictionary<string, int[]>>(File.ReadAllText(yol, Encoding.UTF8)))
                gunler[Widget.Anahtar(Oku(k.Key))] = new Gun { Biten = k.Value[0], Toplam = k.Value[1], Asama = Math.Max(0, Math.Min(k.Value[2], 3)) };
        }
        catch { gunler.Clear(); try { File.Copy(yol, yol + ".bozuk", true); } catch { } } // listeden yeniden kurulur
    }

    static DateTime Oku(string s) { return DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); }

    public DateTime? Ilk { get { return gunler.Count == 0 ? (DateTime?)null : Oku(gunler.Keys.First()); } }
    public Gun Al(DateTime g) { Gun x; return gunler.TryGetValue(Widget.Anahtar(g), out x) ? x : null; }

    /// Bitki çıkan günlerin sayısı; gün verilirse yalnız ondan öncekiler.
    public int Sayi(DateTime? once = null)
    {
        string a = once.HasValue ? Widget.Anahtar(once.Value) : null;
        return gunler.Count(k => k.Value.Asama > 0 && (a == null || string.CompareOrdinal(k.Key, a) < 0));
    }

    internal static int Asama(int biten, int toplam) { return biten <= 0 ? 0 : biten >= toplam ? 3 : biten * 2 >= toplam ? 2 : 1; }

    /// Bugünün sayısını yazar. Bitki yalnız tik geri alınınca küçülür; yeni iş eklemek ya da biten işi silmek küçültmez.
    public void Yaz(DateTime bugun, int biten, int toplam, bool geriAlindi, List<Gorev> gorevler)
    {
        string a = Widget.Anahtar(bugun);
        Gun g;
        bool yeni = !gunler.TryGetValue(a, out g);
        if (yeni) { Doldur(bugun, gorevler); gunler[a] = g = new Gun(); }
        if (!geriAlindi) biten = Math.Max(biten, g.Biten);
        toplam = Math.Max(toplam, biten);
        int asama = Asama(biten, toplam);
        if (!geriAlindi) asama = Math.Max(asama, g.Asama);
        if (!yeni && g.Biten == biten && g.Toplam == toplam && g.Asama == asama) return;
        g.Biten = biten; g.Toplam = toplam; g.Asama = asama;
        Kaydet();
    }

    /// Kaydı olmayan geçmiş günleri işlerin tik tarihlerinden çıkarır: ilk açılışta hepsini, sonra bilgisayarın kapalı olduğu günleri.
    void Doldur(DateTime bugun, List<Gorev> gorevler)
    {
        string bas = gunler.Count > 0 ? gunler.Keys.Last() : gorevler.SelectMany(g => g.bitenler).OrderBy(b => b, StringComparer.Ordinal).FirstOrDefault();
        if (bas == null) return;
        DateTime d;
        if (!DateTime.TryParseExact(bas, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d)) return;
        if (d < bugun.AddYears(-3)) d = bugun.AddYears(-3);
        for (; d < bugun; d = d.AddDays(1))
        {
            string a = Widget.Anahtar(d);
            if (gunler.ContainsKey(a)) continue;
            int biten = gorevler.Count(g => g.bitenler.Contains(a)), kalan = gorevler.Count(g => !g.bitenler.Contains(a) && Bekliyordu(g, d, a));
            gunler[a] = new Gun { Biten = biten, Toplam = biten + kalan, Asama = Asama(biten, biten + kalan) };
        }
    }

    static bool Bekliyordu(Gorev g, DateTime d, string a)
    {
        bool once = g.bitenler.Any(b => string.CompareOrdinal(b, a) < 0);
        if (g.tekrar == "yok") return !once && string.CompareOrdinal(g.tarih, a) <= 0;
        return once && (g.tekrar == "hergun" || g.gunler != null && g.gunler.Contains(Widget.HaftaGunu(d))); // rutin, ilk tikinden önce yok sayılır
    }

    void Kaydet()
    {
        try
        {
            string gecici = yol + ".tmp";
            File.WriteAllText(gecici, "{\n" + string.Join(",\n", gunler.Select(k => "  \"" + k.Key + "\": [" + k.Value.Biten + ", " + k.Value.Toplam + ", " + k.Value.Asama + "]")) + "\n}\n", new UTF8Encoding(false));
            if (File.Exists(yol)) File.Replace(gecici, yol, null); else File.Move(gecici, yol);
        }
        catch { } // bir sonraki tikte yeniden dener
    }
}

/// Bir ayın bahçesini piksel piksel çizer. Yeni bitki: ilgili mevsime piksel satırları ("/" ile ayrılır).
static class BahceResmi
{
    internal const int W = 146, H = 84, HW = 134, HH = 46; // ay ve hafta resmi

    class Mevsim
    {
        public readonly string Cim, Koyu, Gok; public readonly string[][] Bitkiler; // filizler, çiçekler, ağaçlar
        public Mevsim(string cim, string koyu, string gok, string[][] b) { Cim = cim; Koyu = koyu; Gok = gok; Bitkiler = b; }
    }

    static readonly Dictionary<char, string> Renkler = new Dictionary<char, string> { { 'B', "#F7F4EC" }, { 'b', "#6FA3D8" }, { 'd', "#3F7345" }, { 'e', "#E58A3A" }, { 'g', "#5E9B52" }, { 'h', "#7DB865" }, { 'j', "#D8F08A" }, { 'k', "#2F5A45" }, { 'l', "#B79BE0" }, { 'n', "#5C4030" }, { 'p', "#F0A9C4" }, { 'q', "#D9789E" }, { 'r', "#D2553F" }, { 't', "#7A5236" }, { 'v', "#2F6B3A" }, { 'w', "#FFFFFF" }, { 'y', "#F2C84B" } };
    static readonly Mevsim[] Mevsimler = {
        new Mevsim("#E9F0F6", "#D3DFEA", "#8FA9C4", new[] {
            new[] { "gg.gg/.gvg./..v../..v.." },
            new[] { "..vv../.v..v./.v..ww/v...ww/vg.w.w/vg..../vg.g../.vg...", ".bbb./bbbbb/bbybb/bbbbb/.bbb./..v../jjv../..vjj/..v..", ".ppp./ppppp/ppypp/ppppp/.ppp./..v../jjv../..vjj/..v.." },
            new[] { "....w..../...wkk.../...kkk.../..wwkkk../..kkkkk../.wwwkkkk./.kkkkkkk./wwwkkkkkk/kkkkkkkkk/....t..../....t....", "....w..../...wkk.../...kkk.../..wwkkk../..kkkkk../.wwwkkkk./.kkkkkkk./wwwkkkkkk/kkkkkkkkk/....t..../....t....", "..w....w../.t.t..t.t./..tt.tt.../.w.ttt..w./t...tt.t../.tt.ttt.../...tt...../...tt...../...tt....." } }),
        new Mevsim("#8CC46C", "#79B25C", "#BFE0EE", new[] {
            new[] { "jj.jj/.jvj./..v../..v.." },
            new[] { "q.q.q/qqqqq/qqqqq/.qqq./..v../j.v.j/.jvj./..v..", "y.y.y/yyyyy/yyyyy/.yyy./..v../j.v.j/.jvj./..v..", ".www./wwwww/wwyww/wwwww/.www./..v../jjv../..vjj/..v..", ".lll./lllll/llyll/lllll/.lll./..v../jjv../..vjj/..v..", "r.r.r/rrrrr/rrrrr/.rrr./..v../j.v.j/.jvj./..v.." },
            new[] { "...pppp.../.ppppppwp./ppwppppppp/pppppwpppw/pwpppppppp/.pppwppwp./...pttp.../....tt..../....tt..../....tt....", "...pppp.../.ppppppqp./ppqppppppp/pppppqpppq/pqpppppppp/.pppqppqp./...pttp.../....tt..../....tt..../....tt....", "...hhhh.../.hhhhhhgh./hhghhhhhhh/hhhhhghhhg/hghhhhhhhh/.hhhghhgh./...htth.../....tt..../....tt..../....tt...." } }),
        new Mevsim("#79B558", "#68A44B", "#9FD4F0", new[] {
            new[] { "jj.jj/.jvj./..v../..v.." },
            new[] { "..y.y../.yyyyy./yynnnyy/.ynnny./yynnnyy/.yyyyy./..yvy../...v.../.jjv.../...vjj./...v...", ".rrr./rrrrr/rryrr/rrrrr/.rrr./..v../jjv../..vjj/..v..", ".www./wwwww/wwyww/wwwww/.www./..v../jjv../..vjj/..v..", ".lll./lllll/llwll/lllll/.lll./..v../jjv../..vjj/..v.." },
            new[] { "...gggg.../.ggggggrg./ggrggggggg/gggggrgggr/grgggggggg/.gggrggrg./...gttg.../....tt..../....tt..../....tt....", "...gggg.../.gggggghg./gghggggggg/ggggghgggh/ghgggggggg/.ggghgghg./...gttg.../....tt..../....tt..../....tt....", "...dddd.../.ddddddgd./ddgddddddd/dddddgdddg/dgdddddddd/.dddgddgd./...dttd.../....tt..../....tt..../....tt...." } }),
        new Mevsim("#C9A85A", "#B8964B", "#E6CFAE", new[] {
            new[] { "jj.jj/.jvj./..v../..v.." },
            new[] { "..rrr../.rrwrr./rwrrrrr/rrrrwrr/..BBB../..BBB../..BBB..", ".eee./eeeee/eenee/eeeee/.eee./..v../jjv../..vjj/..v..", ".qqq./qqqqq/qqyqq/qqqqq/.qqq./..v../jjv../..vjj/..v.." },
            new[] { "...eeee.../.eeeeeeye./eeyeeeeeee/eeeeeyeeey/eyeeeeeeee/.eeeyeeye./...ette.../....tt..../....tt..../....tt....", "...rrrr.../.rrrrrrer./rrerrrrrrr/rrrrrerrre/rerrrrrrrr/.rrrerrer./...rttr.../....tt..../....tt..../....tt....", "...yyyy.../.yyyyyyey./yyeyyyyyyy/yyyyyeyyye/yeyyyyyyyy/.yyyeyyey./...ytty.../....tt..../....tt..../....tt...." } }) };

    /// O günün toprağının ortası.
    internal static void Yer(int gun, out int x, out int y) { int i = gun - 1, sira = i / 11; x = 9 + i % 11 * 12 + sira % 2 * 4; y = 35 + sira * 20; }

    static int Renk(string s) { var c = (Color)ColorConverter.ConvertFromString(s); return unchecked((int)0xFF000000) | c.R << 16 | c.G << 8 | c.B; }

    /// Gün için hep aynı sonucu veren karışık sayı.
    static int Sec(DateTime g, int n) { uint h = unchecked((uint)(g.Year * 372 + g.Month * 31 + g.Day) * 2654435761u); return (int)((h >> 12) % (uint)n); }

    /// O günün bitkisinin piksel satırları.
    internal static string[] Bitki(DateTime gun, int asama) { var cesit = Mevsimler[gun.Month % 12 / 3].Bitkiler[asama - 1]; return cesit[Sec(gun, cesit.Length)].Split('/'); }

    /// Piksel satırlarını saydam zeminli resme çevirir.
    internal static BitmapSource Parca(params string[] satirlar)
    {
        int en = satirlar.Max(s => s.Length), boy = satirlar.Length;
        var p = new int[en * boy];
        for (int j = 0; j < boy; j++) for (int i = 0; i < satirlar[j].Length; i++) if (satirlar[j][i] != '.') p[j * en + i] = Renk(Renkler[satirlar[j][i]]);
        var r = BitmapSource.Create(en, boy, 96, 96, PixelFormats.Bgra32, null, p, en * 4);
        r.Freeze();
        return r;
    }

    internal static BitmapSource Ciz(Bahce bahce, DateTime ay, DateTime bugun)
    {
        var t = new Tuval(W, H);
        Action<int, int, int, int, int> k = t.Kutu;
        int no = ay.Month % 12 / 3;
        var m = Mevsimler[no];
        var zar = new Random(ay.Year * 12 + ay.Month);
        int beyaz = Renk("#FFFFFF"), cim = Renk(m.Cim), koyu = Renk(m.Koyu), gunes = Renk("#FFF3C4");

        k(0, 0, W, 20, Renk(m.Gok));
        if (no == 0) for (int i = 0; i < 22; i++) k(zar.Next(W), zar.Next(18), 1, 1, beyaz);
        else
        {
            k(122, 4, 8, 8, gunes); k(121, 6, 10, 4, gunes);
            int b1 = 8 + zar.Next(20), b2 = 55 + zar.Next(30);
            k(b1, 7, 14, 3, beyaz); k(b1 + 3, 5, 7, 2, beyaz); k(b2, 4, 14, 3, beyaz); k(b2 + 3, 2, 7, 2, beyaz);
        }
        k(0, 20, W, H - 20, cim);
        for (int i = 0; i < W; i += 3) k(i, 19 + i / 3 % 2, 2, 1, cim);
        for (int i = 0; i < 75; i++) k(zar.Next(W), zar.Next(23, H - 1), 2, 1, koyu);

        for (int g = 1; g <= DateTime.DaysInMonth(ay.Year, ay.Month); g++)
        {
            var gun = new DateTime(ay.Year, ay.Month, g);
            var kayit = gun > bugun ? null : bahce.Al(gun);
            if (kayit == null) continue;
            int x, y; Yer(g, out x, out y);
            t.Gun(x, y, gun, kayit.Asama);
        }
        return t.Resim();
    }

    /// Haftanın kartındaki manzara: pazartesiden pazara yedi bitki, sağda Tiktik'e boş yer.
    internal static BitmapSource Hafta(Bahce bahce, DateTime pazartesi)
    {
        var t = new Tuval(HW, HH);
        DateTime pazar = pazartesi.AddDays(6);
        int no = pazar.Month % 12 / 3;
        var m = Mevsimler[no];
        var zar = new Random(pazartesi.Year * 372 + pazartesi.DayOfYear);
        int beyaz = Renk("#FFFFFF"), cim = Renk(m.Cim), koyu = Renk(m.Koyu), gunes = Renk("#FFF3C4");
        t.Kutu(0, 0, HW, 26, Renk(m.Gok));
        if (no == 0) for (int i = 0; i < 26; i++) t.Kutu(zar.Next(HW), zar.Next(24), 1, 1, beyaz);
        else
        {
            t.Kutu(112, 3, 8, 8, gunes); t.Kutu(111, 5, 10, 4, gunes);
            int b = 12 + zar.Next(60); t.Kutu(b, 7, 14, 3, beyaz); t.Kutu(b + 3, 5, 7, 2, beyaz);
        }
        t.Kutu(0, 26, HW, HH - 26, cim);
        for (int i = 0; i < HW; i += 3) t.Kutu(i, 25 + i / 3 % 2, 2, 1, cim);
        for (int i = 0; i < 34; i++) t.Kutu(zar.Next(HW), zar.Next(28, HH - 1), 2, 1, koyu);
        for (int i = 0; i < 7; i++)
        {
            var kayit = bahce.Al(pazartesi.AddDays(i));
            if (kayit != null) t.Gun(11 + i * 15, 38, pazartesi.AddDays(i), kayit.Asama);
        }
        return t.Resim();
    }

    class Tuval
    {
        readonly int en, boy; readonly int[] p;
        public Tuval(int w, int h) { en = w; boy = h; p = new int[w * h]; }

        public void Kutu(int x, int y, int w, int h, int c)
        {
            for (int j = Math.Max(0, y); j < Math.Min(boy, y + h); j++) for (int i = Math.Max(0, x); i < Math.Min(en, x + w); i++) p[j * en + i] = c;
        }

        /// Toprağı ve üstünde o günün bitkisini çizer; (x, y) toprağın ortası.
        public void Gun(int x, int y, DateTime gun, int asama)
        {
            Kutu(x - 3, y, 6, 1, Renk(Renkler['t'])); Kutu(x - 2, y + 1, 4, 1, Renk(Renkler['n']));
            if (asama == 0) return;
            var satirlar = Bitki(gun, asama);
            int w = satirlar.Max(s => s.Length);
            for (int j = 0; j < satirlar.Length; j++)
                for (int i = 0; i < satirlar[j].Length; i++)
                    if (satirlar[j][i] != '.') Kutu(x - w / 2 + i, y - satirlar.Length + j, 1, 1, Renk(Renkler[satirlar[j][i]]));
        }

        public BitmapSource Resim()
        {
            var r = BitmapSource.Create(en, boy, 96, 96, PixelFormats.Bgra32, null, p, en * 4);
            r.Freeze();
            return r;
        }
    }
}

/// Ayın bahçesi. Oklarla eski aylara gidilir; bitkinin üstüne gelince o günün sayısı yazar.
public class BahcePenceresi : Pencerecik
{
    const int B = 3;
    readonly Bahce bahce;
    readonly DispatcherTimer su = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
    DateTime ay;
    TextBlock alt;
    Canvas damla1, damla2;

    public BahcePenceresi(Widget w, Bahce b, Action kapandi) : base(w, kapandi)
    {
        bahce = b;
        ay = AyBasi(Widget.Bugun());
        pencere.Width = 500;
        pencere.PreviewKeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Left || e.Key == Key.Right) { e.Handled = true; Git(e.Key == Key.Left ? -1 : 1); }
        };
        su.Tick += delegate
        {
            if (damla1 == null) return;
            bool bir = damla1.Visibility == Visibility.Visible;
            damla1.Visibility = bir ? Visibility.Hidden : Visibility.Visible; damla2.Visibility = bir ? Visibility.Visible : Visibility.Hidden;
        };
        pencere.Closed += delegate { su.Stop(); };
    }

    static DateTime AyBasi(DateTime g) { return new DateTime(g.Year, g.Month, 1); }
    bool Var(int yon) { return yon > 0 ? ay < AyBasi(Widget.Bugun()) : bahce.Ilk.HasValue && ay > AyBasi(bahce.Ilk.Value); }
    void Git(int yon) { if (Var(yon)) { ay = ay.AddMonths(yon); Ciz(); } }

    protected override void Doldur()
    {
        DateTime bugun = Widget.Bugun();
        string ayAdi = ay.ToString(ay.Year == bugun.Year ? "MMMM" : "MMMM yyyy", Dil.Kultur);
        ad.Text = Dil.T(ayAdi + " bahçesi", ayAdi + " garden");

        var resim = new Image { Source = BahceResmi.Ciz(bahce, ay, bugun), Width = BahceResmi.W * B, Height = BahceResmi.H * B, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.NearestNeighbor);
        AutomationProperties.SetName(resim, Ozet(bugun));
        var sahne = new Grid { Width = resim.Width, Height = resim.Height, ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Center };
        sahne.Children.Add(resim);
        TiktikKoy(sahne, bugun);
        sahne.MouseMove += delegate(object s, MouseEventArgs e) { alt.Text = GunYazisi(e.GetPosition(sahne), bugun) ?? Ozet(bugun); };
        sahne.MouseLeave += delegate { alt.Text = Ozet(bugun); };
        icerik.Children.Add(sahne);

        alt = Widget.Yazi(Ozet(bugun), 12.5, "Soluk", new Thickness(8, 0, 8, 0));
        alt.VerticalAlignment = VerticalAlignment.Center;
        var satir = new DockPanel { Margin = new Thickness(0, 10, 0, 0), Height = 28 };
        var ileri = Ok("›", Dil.T("Sonraki ay", "Next month"), 1); var geri = Ok("‹", Dil.T("Önceki ay", "Previous month"), -1);
        satir.Children.Add(ileri); satir.Children.Add(geri); satir.Children.Add(alt);
        icerik.Children.Add(satir);
    }

    Button Ok(string yazi, string aciklama, int yon)
    {
        var d = Dugme(yazi, "SadeDugme", delegate { Git(yon); });
        d.FontSize = 17; d.Padding = new Thickness(11, 0, 11, 3); d.ToolTip = aciklama;
        d.Visibility = Var(yon) ? Visibility.Visible : Visibility.Hidden;
        AutomationProperties.SetName(d, aciklama);
        DockPanel.SetDock(d, Dock.Right);
        return d;
    }

    /// Tiktik bu ayda bugünün bitkisini sular; eski aylarda son bitkinin yanında durur.
    void TiktikKoy(Grid sahne, DateTime bugun)
    {
        bool buAy = ay == AyBasi(bugun);
        int x, y, yon = -1;
        BahceResmi.Yer(buAy ? bugun.Day : DateTime.DaysInMonth(ay.Year, ay.Month), out x, out y);
        bool altta = x + 28 > BahceResmi.W; // satır sonunda alta geçip uzanır, bitkileri kapatmaz
        if (altta) { x -= 16; y += 16; yon = 1; } else { x += 20; y += 1; }
        Action<double, double, bool> poz;
        var t = widget.TiktikKuklasi(out poz);
        damla1 = damla2 = null; su.Stop();
        if (buAy)
        {
            damla1 = new Canvas(); damla2 = new Canvas { Visibility = Visibility.Hidden };
            int ky = altta ? -2 : 1;
            Kiyafet.Ekle(t, 15, ky, "....M..", "MMMMMM.", "MMMM...", "MMMM...");
            Kiyafet.Ekle(damla1, 15, ky + 2, "......C", ".....C.", "......C"); Kiyafet.Ekle(damla2, 15, ky + 2, ".....C.", "......C", ".....C.");
            t.Children.Add(damla1); t.Children.Add(damla2);
            su.Start();
        }
        poz(buAy ? 1 : 0, buAy ? altta ? -1 : 1 : 0, buAy && altta);
        RenderOptions.SetEdgeMode(t, EdgeMode.Aliased);
        t.IsHitTestVisible = false; t.HorizontalAlignment = HorizontalAlignment.Left; t.VerticalAlignment = VerticalAlignment.Top;
        t.RenderTransform = new MatrixTransform(B * yon, 0, 0, B, (x - 8 * yon) * B, (y - 10) * B);
        sahne.Children.Add(t);
    }

    string GunYazisi(Point p, DateTime bugun)
    {
        for (int g = 1; g <= DateTime.DaysInMonth(ay.Year, ay.Month); g++)
        {
            int x, y; BahceResmi.Yer(g, out x, out y);
            if (Math.Abs(p.X / B - x) > 6 || p.Y / B < y - 12 || p.Y / B > y + 3) continue;
            var gun = ay.AddDays(g - 1); var k = gun > bugun ? null : bahce.Al(gun);
            if (k == null) return null;
            return Dil.TamGun(gun) + "  ·  " + (k.Toplam == 0 ? Dil.T("iş yoktu", "no tasks") : k.Biten + "/" + k.Toplam + Dil.T(" iş bitti", " tasks done"));
        }
        return null;
    }

    /// "18 gün: 6 ağaç, 8 çiçek, 3 filiz"
    string Ozet(DateTime bugun)
    {
        var l = Enumerable.Range(0, DateTime.DaysInMonth(ay.Year, ay.Month)).Select(i => ay.AddDays(i)).Where(g => g <= bugun).Select(g => bahce.Al(g)).Where(k => k != null).ToList();
        string[] tr = { "", " filiz", " çiçek", " ağaç" }, en = { "", " sprout", " flower", " tree" };
        var parca = new[] { 3, 2, 1 }.Select(a => new { a, n = l.Count(k => k.Asama == a) }).Where(z => z.n > 0).Select(z => z.n + Dil.T(tr[z.a], en[z.a] + (z.n == 1 ? "" : "s"))).ToList();
        if (parca.Count == 0) return ay == AyBasi(bugun) ? Dil.T("Bugün bir iş bitir, ilk filiz çıksın.", "Finish a task today to grow the first sprout.") : Dil.T("Bu ay toprak dinlendi.", "The soil rested this month.");
        return string.Join(", ", parca);
    }
}
