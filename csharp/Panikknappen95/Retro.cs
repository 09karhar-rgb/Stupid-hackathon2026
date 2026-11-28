using System.Drawing.Drawing2D;

namespace Panikknappen95;

/// <summary>EGA-paletten. 16 färger räcker för alla.</summary>
static class Pal
{
    public static readonly Color Black = Color.FromArgb(0x00, 0x00, 0x00);
    public static readonly Color Blue = Color.FromArgb(0x00, 0x00, 0xAA);
    public static readonly Color Green = Color.FromArgb(0x00, 0xAA, 0x00);
    public static readonly Color Cyan = Color.FromArgb(0x00, 0xAA, 0xAA);
    public static readonly Color Red = Color.FromArgb(0xAA, 0x00, 0x00);
    public static readonly Color Magenta = Color.FromArgb(0xAA, 0x00, 0xAA);
    public static readonly Color Brown = Color.FromArgb(0xAA, 0x55, 0x00);
    public static readonly Color LightGray = Color.FromArgb(0xAA, 0xAA, 0xAA);
    public static readonly Color DarkGray = Color.FromArgb(0x55, 0x55, 0x55);
    public static readonly Color LightBlue = Color.FromArgb(0x55, 0x55, 0xFF);
    public static readonly Color LightGreen = Color.FromArgb(0x55, 0xFF, 0x55);
    public static readonly Color LightCyan = Color.FromArgb(0x55, 0xFF, 0xFF);
    public static readonly Color LightRed = Color.FromArgb(0xFF, 0x55, 0x55);
    public static readonly Color LightMagenta = Color.FromArgb(0xFF, 0x55, 0xFF);
    public static readonly Color Yellow = Color.FromArgb(0xFF, 0xFF, 0x55);
    public static readonly Color White = Color.FromArgb(0xFF, 0xFF, 0xFF);

    public static readonly Color[] All =
    {
        Black, Blue, Green, Cyan, Red, Magenta, Brown, LightGray,
        DarkGray, LightBlue, LightGreen, LightCyan, LightRed, LightMagenta, Yellow, White,
    };
    public static readonly Color[] Bright = { LightBlue, LightGreen, LightCyan, LightRed, LightMagenta, Yellow, White };
}

/// <summary>Handritat 5x7-typsnitt. Allt blir versaler, för att det är 1995.</summary>
static class PixelFont
{
    public const int W = 5, H = 7, Advance = 6, LineHeight = 9;

    static readonly Dictionary<char, bool[,]> Glyphs = new();

    static PixelFont()
    {
        var src = new Dictionary<char, string>
        {
            ['A'] = ".###.|#...#|#...#|#####|#...#|#...#|#...#",
            ['B'] = "####.|#...#|#...#|####.|#...#|#...#|####.",
            ['C'] = ".###.|#...#|#....|#....|#....|#...#|.###.",
            ['D'] = "####.|#...#|#...#|#...#|#...#|#...#|####.",
            ['E'] = "#####|#....|#....|####.|#....|#....|#####",
            ['F'] = "#####|#....|#....|####.|#....|#....|#....",
            ['G'] = ".###.|#...#|#....|#.###|#...#|#...#|.####",
            ['H'] = "#...#|#...#|#...#|#####|#...#|#...#|#...#",
            ['I'] = ".###.|..#..|..#..|..#..|..#..|..#..|.###.",
            ['J'] = "..###|...#.|...#.|...#.|...#.|#..#.|.##..",
            ['K'] = "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#",
            ['L'] = "#....|#....|#....|#....|#....|#....|#####",
            ['M'] = "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#",
            ['N'] = "#...#|#...#|##..#|#.#.#|#..##|#...#|#...#",
            ['O'] = ".###.|#...#|#...#|#...#|#...#|#...#|.###.",
            ['P'] = "####.|#...#|#...#|####.|#....|#....|#....",
            ['Q'] = ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#",
            ['R'] = "####.|#...#|#...#|####.|#.#..|#..#.|#...#",
            ['S'] = ".####|#....|#....|.###.|....#|....#|####.",
            ['T'] = "#####|..#..|..#..|..#..|..#..|..#..|..#..",
            ['U'] = "#...#|#...#|#...#|#...#|#...#|#...#|.###.",
            ['V'] = "#...#|#...#|#...#|#...#|#...#|.#.#.|..#..",
            ['W'] = "#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#.",
            ['X'] = "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#",
            ['Y'] = "#...#|#...#|.#.#.|..#..|..#..|..#..|..#..",
            ['Z'] = "#####|....#|...#.|..#..|.#...|#....|#####",
            ['Å'] = "..#..|.....|.###.|#...#|#####|#...#|#...#",
            ['Ä'] = ".#.#.|.....|.###.|#...#|#####|#...#|#...#",
            ['Ö'] = ".#.#.|.....|.###.|#...#|#...#|#...#|.###.",
            ['0'] = ".###.|#...#|#..##|#.#.#|##..#|#...#|.###.",
            ['1'] = "..#..|.##..|..#..|..#..|..#..|..#..|.###.",
            ['2'] = ".###.|#...#|....#|...#.|..#..|.#...|#####",
            ['3'] = "####.|....#|....#|.###.|....#|....#|####.",
            ['4'] = "...#.|..##.|.#.#.|#..#.|#####|...#.|...#.",
            ['5'] = "#####|#....|####.|....#|....#|#...#|.###.",
            ['6'] = ".###.|#....|#....|####.|#...#|#...#|.###.",
            ['7'] = "#####|....#|...#.|..#..|..#..|..#..|..#..",
            ['8'] = ".###.|#...#|#...#|.###.|#...#|#...#|.###.",
            ['9'] = ".###.|#...#|#...#|.####|....#|....#|.###.",
            [' '] = ".....|.....|.....|.....|.....|.....|.....",
            ['.'] = ".....|.....|.....|.....|.....|.##..|.##..",
            [','] = ".....|.....|.....|.....|.##..|..#..|.#...",
            ['!'] = "..#..|..#..|..#..|..#..|..#..|.....|..#..",
            ['?'] = ".###.|#...#|....#|...#.|..#..|.....|..#..",
            [':'] = ".....|.##..|.##..|.....|.##..|.##..|.....",
            [';'] = ".....|.##..|.##..|.....|.##..|..#..|.#...",
            ['-'] = ".....|.....|.....|#####|.....|.....|.....",
            ['+'] = ".....|..#..|..#..|#####|..#..|..#..|.....",
            ['%'] = "##..#|##..#|...#.|..#..|.#...|#..##|#..##",
            ['/'] = "....#|....#|...#.|..#..|.#...|#....|#....",
            ['('] = "...#.|..#..|.#...|.#...|.#...|..#..|...#.",
            [')'] = ".#...|..#..|...#.|...#.|...#.|..#..|.#...",
            ['\''] = "..#..|..#..|.....|.....|.....|.....|.....",
            ['"'] = ".#.#.|.#.#.|.....|.....|.....|.....|.....",
            ['='] = ".....|.....|#####|.....|#####|.....|.....",
            ['<'] = "...#.|..#..|.#...|#....|.#...|..#..|...#.",
            ['>'] = ".#...|..#..|...#.|....#|...#.|..#..|.#...",
            ['*'] = ".....|#.#.#|.###.|#####|.###.|#.#.#|.....",
            ['#'] = ".#.#.|.#.#.|#####|.#.#.|#####|.#.#.|.#.#.",
            ['_'] = ".....|.....|.....|.....|.....|.....|#####",
            ['@'] = "#####|#####|#####|#####|#####|#####|#####",
            ['^'] = "..#..|.###.|#.#.#|..#..|..#..|..#..|..#..",
            ['~'] = ".....|.....|.#...|#.#.#|...#.|.....|.....",
        };
        foreach (var (ch, rows) in src)
        {
            var parts = rows.Split('|');
            var g = new bool[H, W];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    g[y, x] = parts[y][x] == '#';
            Glyphs[ch] = g;
        }
    }

    public static bool[,] Get(char c)
    {
        c = char.ToUpperInvariant(c);
        return Glyphs.TryGetValue(c, out var g) ? g : Glyphs['?'];
    }

    public static int Measure(string s, int scale) => s.Length == 0 ? 0 : (s.Length * Advance - 1) * scale;
}

/// <summary>Ritar på en liten bild (320x200) som sedan skalas upp med kantiga pixlar.</summary>
sealed class Retro : IDisposable
{
    public const int Width = 320, Height = 200;

    public readonly Bitmap Canvas = new(Width, Height);
    readonly Graphics g;
    readonly Dictionary<Color, SolidBrush> brushes = new();

    public Retro()
    {
        g = Graphics.FromImage(Canvas);
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
    }

    SolidBrush B(Color c)
    {
        if (!brushes.TryGetValue(c, out var b)) brushes[c] = b = new SolidBrush(c);
        return b;
    }

    public void Clear(Color c) => g.Clear(c);
    public void Rect(int x, int y, int w, int h, Color c) { if (w > 0 && h > 0) g.FillRectangle(B(c), x, y, w, h); }

    public void Frame(int x, int y, int w, int h, Color c, int t = 1)
    {
        Rect(x, y, w, t, c); Rect(x, y + h - t, w, t, c);
        Rect(x, y, t, h, c); Rect(x + w - t, y, t, h, c);
    }

    /// <summary>Fönster i Windows 3.1-stil, med titelrad.</summary>
    public void Window(int x, int y, int w, int h, string title, Color titleBar, Color body)
    {
        Rect(x + 3, y + 3, w, h, Pal.Black);
        Rect(x, y, w, h, body);
        Frame(x, y, w, h, Pal.Black);
        Rect(x + 1, y + 1, w - 2, 11, titleBar);
        Text(x + 4, y + 3, title, Pal.White);
        Rect(x + w - 11, y + 2, 9, 9, Pal.LightGray);
        Frame(x + w - 11, y + 2, 9, 9, Pal.Black);
        Text(x + w - 9, y + 3, "X", Pal.Black);
    }

    public void Text(int x, int y, string s, Color c, int scale = 1)
    {
        var br = B(c);
        int cx = x;
        foreach (var ch in s)
        {
            var gl = PixelFont.Get(ch);
            for (int gy = 0; gy < PixelFont.H; gy++)
                for (int gx = 0; gx < PixelFont.W; gx++)
                    if (gl[gy, gx]) g.FillRectangle(br, cx + gx * scale, y + gy * scale, scale, scale);
            cx += PixelFont.Advance * scale;
        }
    }

    public void TextShadow(int x, int y, string s, Color c, int scale = 1, Color? shadow = null)
    {
        Text(x + scale, y + scale, s, shadow ?? Pal.Black, scale);
        Text(x, y, s, c, scale);
    }

    public void Center(int y, string s, Color c, int scale = 1, bool shadow = true, int offsetX = 0)
    {
        int x = (Width - PixelFont.Measure(s, scale)) / 2 + offsetX;
        if (shadow) TextShadow(x, y, s, c, scale); else Text(x, y, s, c, scale);
    }

    /// <summary>Radbryter och centrerar. Returnerar y under sista raden.</summary>
    public int Paragraph(int y, string s, Color c, int maxChars = 50, int scale = 1)
    {
        foreach (var line in Wrap(s, maxChars))
        {
            Center(y, line, c, scale);
            y += PixelFont.LineHeight * scale;
        }
        return y;
    }

    public static List<string> Wrap(string s, int maxChars)
    {
        var lines = new List<string>();
        foreach (var para in s.Split('\n'))
        {
            var cur = "";
            foreach (var word in para.Split(' '))
            {
                if (cur.Length == 0) cur = word;
                else if (cur.Length + 1 + word.Length <= maxChars) cur += " " + word;
                else { lines.Add(cur); cur = word; }
            }
            lines.Add(cur);
        }
        return lines;
    }

    public void Dispose()
    {
        foreach (var b in brushes.Values) b.Dispose();
        g.Dispose();
        Canvas.Dispose();
    }
}
