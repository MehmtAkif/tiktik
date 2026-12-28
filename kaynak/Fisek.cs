// Yılbaşı gecesi havai fişekleri: tıklamayı geçiren geçici bir pencere, gösteri bitince kapanır.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

public class Fisek : FrameworkElement
{
    const double W = 760, H = 600;
    class Parca { public double x, y, vx, vy, yas, omur; public int renk; public bool roket; }

    static readonly string[] Renk = { "#E9B949", "#5B8DB8", "#6A9A5B", "#E39AB0", "#C8443C", "#8A6FB0", "#D97757", "#F7F4EC" };
    static readonly Brush[,] firca = Hazirla();
    readonly List<Parca> parcalar = new List<Parca>();
    readonly Random zar = new Random();
    readonly Stopwatch saat = Stopwatch.StartNew();
    Window pencere;
    double son, sure, siradaki;

    static Brush[,] Hazirla()
    {
        var f = new Brush[Renk.Length, 4];
        for (int i = 0; i < Renk.Length; i++)
            for (int j = 0; j < 4; j++)
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Renk[i])) { Opacity = (j + 1) / 4.0 };
                b.Freeze(); f[i, j] = b;
            }
        return f;
    }

    /// (x, taban) fişeklerin çıktığı yer.
    public static Fisek Baslat(double x, double taban, Rect alan, double sn)
    {
        var f = new Fisek { sure = sn, IsHitTestVisible = false };
        RenderOptions.SetEdgeMode(f, EdgeMode.Aliased);
        f.pencere = new Window { Title = "Tiktik havai fişek", Width = W, Height = H, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            ShowActivated = false, AllowsTransparency = true, Background = Brushes.Transparent, IsHitTestVisible = false, Content = f, WindowStartupLocation = WindowStartupLocation.Manual,
            Left = Math.Max(alan.Left, Math.Min(alan.Right - W, x - W / 2)), Top = Math.Max(alan.Top, taban - H) };
        f.pencere.SourceInitialized += delegate
        {
            Widget.MasaustuneBagla(f.pencere, delegate { return true; });
            Widget.TiklamayiGecir(f.pencere);
        };
        f.pencere.Show();
        Widget.KatmaniUygula(new WindowInteropHelper(f.pencere).Handle, true);
        f.cikis = x - f.pencere.Left;
        Kare.Ekle(f.Adim);
        return f;
    }
    double cikis;

    public void Kapat() { Kare.Cikar(Adim); if (pencere != null) { pencere.Close(); pencere = null; } }
    public bool Bitti { get { return pencere == null; } }
    public int Adet { get { return parcalar.Count; } }

    void Adim()
    {
        double an = saat.Elapsed.TotalSeconds, dt = Math.Min(an - son, 0.05); son = an;
        if (an > siradaki && an < sure)
        {
            bool final = an > sure - 2.2;
            siradaki = an + (final ? 0.16 : 0.28 + zar.NextDouble() * 0.4);
            double yuk = 260 + zar.NextDouble() * 250;
            parcalar.Add(new Parca { roket = true, x = cikis + zar.Next(-30, 31), y = H - 20, vx = zar.Next(-150, 151), vy = -Math.Sqrt(2 * 420 * yuk), renk = zar.Next(Renk.Length), omur = 9 });
        }
        for (int i = parcalar.Count - 1; i >= 0; i--)
        {
            var p = parcalar[i];
            p.yas += dt; p.x += p.vx * dt; p.y += p.vy * dt;
            if (p.roket)
            {
                p.vy += 420 * dt;
                if (p.vy > -30) { parcalar.RemoveAt(i); Patlat(p); }
                continue;
            }
            double s = Math.Exp(-1.7 * dt); p.vx *= s; p.vy = p.vy * s + 90 * dt;
            if (p.yas > p.omur) parcalar.RemoveAt(i);
        }
        if (an >= sure && parcalar.Count == 0) { Kapat(); return; }
        InvalidateVisual();
    }

    void Patlat(Parca r)
    {
        int ikinci = zar.Next(Renk.Length); bool dolu = zar.Next(3) == 0;
        for (int k = 0; k < 3; k++) // iç içe üç halka ya da dağınık top
            for (int i = 0; i < 30; i++)
            {
                double a = Math.PI * 2 * (i + k * 0.33) / 30, h = dolu ? 40 + zar.NextDouble() * 250 : 280 - k * 85 + zar.NextDouble() * 18;
                parcalar.Add(new Parca { x = r.x, y = r.y, vx = Math.Cos(a) * h, vy = Math.Sin(a) * h, renk = k == 1 ? ikinci : r.renk, omur = 1.1 + zar.NextDouble() * 0.7 });
            }
    }

    protected override void OnRender(DrawingContext d)
    {
        foreach (var p in parcalar)
        {
            int k = p.roket ? 3 : (int)Math.Max(0, Math.Min(3, 4.6 * (1 - p.yas / p.omur)));
            double b = p.roket ? 5 : p.yas < p.omur * 0.6 ? 5 : 4;
            for (int iz = 2; iz > 0; iz--) // ışık izi
                if (k - iz >= 0) d.DrawRectangle(firca[p.renk, k - iz], null, new Rect(Math.Round(p.x - p.vx * 0.045 * iz), Math.Round(p.y - p.vy * 0.045 * iz), b - iz, b - iz));
            d.DrawRectangle(firca[p.renk, k], null, new Rect(Math.Round(p.x), Math.Round(p.y), b, b));
        }
    }
}
