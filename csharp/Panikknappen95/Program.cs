using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Panikknappen95;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new GameForm());
    }
}

/// <summary>Fönstret. Skalar upp 320x200-bilden med kantiga pixlar och lägger på scanlines.</summary>
sealed class GameForm : Form
{
    readonly Retro retro = new();
    readonly Audio audio = new();
    readonly Arduino arduino = new();
    readonly Game game;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    readonly Stopwatch sw = Stopwatch.StartNew();
    readonly HashSet<Keys> held = new();
    readonly Random rng = new();
    double last;
    bool fullscreen;

    public GameForm()
    {
        game = new Game(audio);
        Text = "PANIKKNAPPEN 95";
        ClientSize = new Size(960, 600);
        MinimumSize = new Size(360, 260);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        DoubleBuffered = true;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    void Tick()
    {
        double now = sw.Elapsed.TotalSeconds;
        double dt = Math.Min(0.1, now - last);
        last = now;

        while (arduino.Buttons.TryDequeue(out int b)) game.Input(b);
        game.Status = arduino.Status;
        game.Update(dt);
        if (Text != game.WindowTitle) Text = game.WindowTitle;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        game.Draw(retro);

        var g = e.Graphics;
        g.Clear(Color.Black);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;

        int scale = Math.Max(1, Math.Min(ClientSize.Width / Retro.Width, ClientSize.Height / Retro.Height));
        int w = Retro.Width * scale, h = Retro.Height * scale;
        int x = (ClientSize.Width - w) / 2, y = (ClientSize.Height - h) / 2;
        if (game.Shake > 0)
        {
            int s = (int)(game.Shake * scale / 2);
            x += rng.Next(-s, s + 1);
            y += rng.Next(-s, s + 1);
        }
        g.DrawImage(retro.Canvas, new Rectangle(x, y, w, h));

        // scanlines, för att det ska kännas som en tjock-tv
        if (scale >= 3)
        {
            using var pen = new Pen(Color.FromArgb(70, 0, 0, 0), Math.Max(1, scale / 3));
            for (int ly = y + scale - 1; ly < y + h; ly += scale) g.DrawLine(pen, x, ly, x + w, ly);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!held.Add(e.KeyCode)) return; // ignorera auto-repeat: håller man inne räknas det inte
        int b = e.KeyCode switch
        {
            Keys.Space or Keys.Enter => 0,
            Keys.D1 or Keys.NumPad1 or Keys.Left => 1,
            Keys.D2 or Keys.NumPad2 or Keys.Up => 2,
            Keys.D3 or Keys.NumPad3 or Keys.Right => 3,
            Keys.D4 or Keys.NumPad4 or Keys.Down => 4,
            _ => -1,
        };
        if (b >= 0) { game.Input(b); e.Handled = true; e.SuppressKeyPress = true; return; }

        switch (e.KeyCode)
        {
            case Keys.M: audio.Muted = !audio.Muted; break;
            case Keys.Escape: Close(); break;
            case Keys.F11: ToggleFullscreen(); break;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyUp(KeyEventArgs e) => held.Remove(e.KeyCode);

    protected override void OnMouseDown(MouseEventArgs e) => game.Input(0);

    void ToggleFullscreen()
    {
        fullscreen = !fullscreen;
        FormBorderStyle = fullscreen ? FormBorderStyle.None : FormBorderStyle.Sizable;
        WindowState = fullscreen ? FormWindowState.Maximized : FormWindowState.Normal;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        arduino.Dispose();
        audio.Dispose();
        retro.Dispose();
        base.OnFormClosed(e);
    }
}
