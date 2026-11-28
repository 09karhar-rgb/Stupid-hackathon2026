namespace Panikknappen95;

/// <summary>Basklass. Knapp 0 = mos-knappen, 1–4 = svarsknapparna.</summary>
abstract class Minigame
{
    public string Title = "MINIGAME";
    public double Duration = 5;
    public double T;
    /// <summary>Sekunder i början då tryck ignoreras, så att mosandet inte råkar svara.</summary>
    public double Grace = 0.35;
    public bool TimeoutWins;
    public bool? Result;
    public string ResultText;

    protected Game G;
    protected Audio A => G.Audio;
    protected Random R => G.Rng;

    public void Begin(Game g) { G = g; Start(); }
    protected virtual void Start() { }
    public virtual void Update(double dt) { }

    public void Press(int b)
    {
        if (Result != null || T < Grace) return;
        OnInput(b);
    }
    protected abstract void OnInput(int b);
    public abstract void Draw(Retro r);

    protected void Win(string msg = null) { if (Result == null) { Result = true; ResultText = msg; } }
    protected void Lose(string msg) { if (Result == null) { Result = false; ResultText = msg; } }

    // ---------- hjälpare ----------
    public static readonly Color[] KeyColors = { Pal.LightGray, Pal.LightRed, Pal.LightBlue, Pal.LightGreen, Pal.Yellow };

    public static void Badge(Retro r, int x, int y, int n)
    {
        r.Rect(x, y, 11, 11, KeyColors[n]);
        r.Frame(x, y, 11, 11, Pal.Black);
        r.Text(x + 3, y + 2, n == 0 ? "M" : n.ToString(), Pal.Black);
    }

    /// <summary>Fyra svarsrutor, 2x2. mark: index (0–3) att färga grönt/rött.</summary>
    public static void Options(Retro r, int y, string[] labels, int right = -1, int wrong = -1)
    {
        for (int i = 0; i < labels.Length; i++)
        {
            int x = 10 + (i % 2) * 152, yy = y + (i / 2) * 26;
            var bg = i == right ? Pal.Green : i == wrong ? Pal.Red : Pal.Blue;
            r.Rect(x + 2, yy + 2, 146, 22, Pal.Black);
            r.Rect(x, yy, 146, 22, bg);
            r.Frame(x, yy, 146, 22, Pal.White);
            Badge(r, x + 5, yy + 6, i + 1);
            r.Text(x + 22, yy + 8, labels[i], Pal.White);
        }
    }
}

// =====================================================================

sealed class Captcha : Minigame
{
    int stage, correct, wrong = -1;
    readonly string[] pics = { "LJUS", "TRÄD", "BIL", "STEN" };
    int[] order;

    protected override void Start()
    {
        Title = "CAPTCHA";
        Duration = 8;
        order = new[] { 0, 1, 2, 3 }.OrderBy(_ => R.Next()).ToArray();
        correct = Array.IndexOf(order, 0);
    }

    protected override void OnInput(int b)
    {
        if (b == 0) return;
        if (stage == 0)
        {
            switch (b)
            {
                case 2: stage = 1; A.Good(); break;
                case 1: Lose("ROBOTAR FÅR INTE SPELA."); break;
                case 3: Lose("OSÄKERHET ÄR TYPISKT FÖR ROBOTAR."); break;
                default: Lose("BEEP BOOP. AVSLÖJAD."); break;
            }
        }
        else
        {
            if (b - 1 == correct) Win("GRATTIS, DU ÄR MÄNNISKA. TROR VI.");
            else { wrong = b - 1; Lose($"DET DÄR VAR EN {pics[order[b - 1]]}."); }
        }
    }

    public override void Draw(Retro r)
    {
        if (stage == 0)
        {
            r.Center(60, "ÄR DU EN ROBOT?", Pal.White, 2);
            Options(r, 100, new[] { "JA", "NEJ", "KANSKE", "BEEP BOOP" });
            return;
        }
        r.Center(52, "VÄLJ RUTAN MED ETT TRAFIKLJUS", Pal.White);
        for (int i = 0; i < 4; i++)
        {
            int x = 14 + i * 76, y = 70;
            var frame = Result != null && i == correct ? Pal.LightGreen : i == wrong ? Pal.LightRed : Pal.White;
            r.Rect(x, y, 64, 64, Pal.LightGray);
            r.Frame(x, y, 64, 64, frame, 2);
            DrawPic(r, order[i], x, y);
            Badge(r, x + 26, y + 70, i + 1);
        }
    }

    static void DrawPic(Retro r, int kind, int x, int y)
    {
        switch (kind)
        {
            case 0: // trafikljus
                r.Rect(x + 24, y + 8, 16, 44, Pal.Black);
                r.Rect(x + 28, y + 12, 8, 8, Pal.LightRed);
                r.Rect(x + 28, y + 26, 8, 8, Pal.Yellow);
                r.Rect(x + 28, y + 40, 8, 8, Pal.LightGreen);
                r.Rect(x + 30, y + 52, 4, 8, Pal.DarkGray);
                break;
            case 1: // träd
                r.Rect(x + 28, y + 40, 8, 18, Pal.Brown);
                r.Rect(x + 16, y + 10, 32, 32, Pal.Green);
                r.Rect(x + 22, y + 4, 20, 8, Pal.Green);
                break;
            case 2: // bil
                r.Rect(x + 8, y + 30, 48, 14, Pal.Red);
                r.Rect(x + 18, y + 20, 26, 12, Pal.Red);
                r.Rect(x + 22, y + 23, 8, 6, Pal.LightCyan);
                r.Rect(x + 14, y + 42, 8, 8, Pal.Black);
                r.Rect(x + 42, y + 42, 8, 8, Pal.Black);
                break;
            default: // sten (det är en sten)
                r.Rect(x + 14, y + 26, 36, 24, Pal.DarkGray);
                r.Rect(x + 20, y + 20, 22, 8, Pal.DarkGray);
                r.Text(x + 20, y + 54, "STEN", Pal.Black);
                break;
        }
    }
}

// =====================================================================

sealed class Mathy : Minigame
{
    string question;
    string[] labels;
    bool[] ok;
    int right = -1, wrong = -1;

    protected override void Start()
    {
        Title = "MATTEPROV";
        Duration = 4.5;
        int kind = R.Next(5);
        if (kind == 0)
        {
            question = "2 + 2 = ?";
            labels = new[] { "4", "FYRA", "IV", "FISK" };
            ok = new[] { true, true, true, false };
        }
        else if (kind == 1)
        {
            question = "0 / 0 = ?";
            labels = new[] { "0", "1", "OÄNDLIGT", "ERROR" };
            ok = new[] { false, false, false, true };
        }
        else
        {
            int a = R.Next(6, 13), b = R.Next(3, 13);
            bool mul = R.Next(2) == 0;
            int ans = mul ? a * b : a + b;
            question = mul ? $"{a} X {b} = ?" : $"{a} + {b} = ?";
            var vals = new HashSet<int> { ans };
            while (vals.Count < 4) vals.Add(ans + R.Next(-12, 13));
            var arr = vals.OrderBy(_ => R.Next()).ToArray();
            labels = arr.Select(v => v.ToString()).ToArray();
            ok = arr.Select(v => v == ans).ToArray();
        }
    }

    protected override void OnInput(int b)
    {
        if (b == 0) return;
        int i = b - 1;
        right = Array.IndexOf(ok, true);
        if (ok[i]) { right = i; Win(labels[i] == "FYRA" || labels[i] == "IV" ? "TEKNISKT SETT RÄTT." : null); }
        else { wrong = i; Lose(labels[i] == "FISK" ? "FISK ÄR INGET TAL. TROR VI." : "MATTE ÄR SVÅRT, VI VET."); }
    }

    public override void Draw(Retro r)
    {
        r.Center(62, question, Pal.Yellow, 3);
        Options(r, 106, labels, right, wrong);
    }
}

// =====================================================================

sealed class Simon : Minigame
{
    int[] seq, answer;
    int pos;
    bool backwards;
    const double StepTime = 0.5;
    double ShowTime => seq.Length * StepTime + 0.2;
    readonly List<int> typed = new();

    protected override void Start()
    {
        Title = "KOM IHÅG";
        int len = Math.Min(8, 4 + G.SimonPlays++);   // en till varje gång. för att vi kan.
        seq = Enumerable.Range(0, len).Select(_ => R.Next(1, 5)).ToArray();
        backwards = len >= 5 && R.Next(100) < 40;
        answer = backwards ? seq.Reverse().ToArray() : seq;
        if (backwards) Title = "KOM IHÅG (BAKLÄNGES)";
        Duration = ShowTime + 2.5 + len * 0.6;
        Grace = 0;
    }

    int shown = -1;
    public override void Update(double dt)
    {
        if (T < ShowTime)
        {
            int step = (int)(T / StepTime);
            bool on = step < seq.Length && T % StepTime < StepTime * 0.7;
            int cur = on ? step : -1;
            if (cur != shown && cur >= 0) A.Beep(300 + seq[cur] * 120, 0.12);
            shown = cur;
        }
    }

    protected override void OnInput(int b)
    {
        if (T < ShowTime || b == 0) return;
        typed.Add(b);
        if (b != answer[pos]) { Lose($"RÄTT VAR {string.Join("-", answer)}. NÄSTAN. NEJ, INTE ALLS."); return; }
        A.Beep(300 + b * 120, 0.08);
        if (++pos >= answer.Length) Win(backwards ? "BAKLÄNGES OCH ALLT. IMPONERANDE. TYP." : null);
    }

    public override void Draw(Retro r)
    {
        if (T < ShowTime)
        {
            r.Center(56, "MEMORERA!", Pal.White, 2);
            if (shown >= 0)
            {
                int n = seq[shown];
                r.Rect(130, 82, 60, 60, KeyColors[n]);
                r.Frame(130, 82, 60, 60, Pal.White, 2);
                r.Center(98, n.ToString(), Pal.Black, 4, false);
            }
            return;
        }
        r.Center(56, backwards ? "DIN TUR. BAKLÄNGES!" : "DIN TUR. SAMMA ORDNING.", backwards ? Pal.Yellow : Pal.White);
        for (int i = 0; i < seq.Length; i++)
        {
            int x = 160 - seq.Length * 18 + i * 36;
            r.Frame(x, 84, 26, 26, Pal.White);
            if (i < typed.Count) Badge(r, x + 7, 91, typed[i]);
            else r.Text(x + 10, 94, "?", Pal.LightGray);
        }
        r.Center(130, "1  2  3  4", Pal.LightGray, 2);
    }
}

// =====================================================================

sealed class Reaction : Minigame
{
    double goAt, fakeAt;

    protected override void Start()
    {
        Title = "REAKTIONSTEST";
        goAt = 1.3 + R.NextDouble() * 1.8;
        fakeAt = 0.5 + R.NextDouble() * (goAt - 0.9);
        Duration = goAt + 0.6;
    }

    bool Go => T >= goAt;
    bool Fake => T >= fakeAt && T < fakeAt + 0.3;

    protected override void OnInput(int b)
    {
        if (!Go) Lose(Fake ? "DET VAR GRÖNISH. INTE GRÖNT." : "FÖR TIDIGT. SKÄMS.");
        else Win($"{(int)((T - goAt) * 1000)} MS. GODKÄNT. NÄSTAN.");
    }

    public override void Draw(Retro r)
    {
        var c = Go ? Pal.LightGreen : Fake ? Pal.Green : Pal.Red;
        r.Rect(60, 52, 200, 90, c);
        r.Frame(60, 52, 200, 90, Pal.White, 2);
        r.Center(80, Go ? "TRYCK!!!" : Fake ? "GRÖ..." : "VÄNTA...", Pal.Black, 3, false);
        r.Center(150, "TRYCK NÄR DET BLIR GRÖNT. BARA DÅ.", Pal.White);
    }
}

// =====================================================================

sealed class DontTouch : Minigame
{
    static readonly string[] Lines =
    {
        "SNÄLLA TRYCK", "BARA EN GÅNG", "INGEN SER", "DU VILL JU", "+50 TRYCK!!", "JAG ÄR SÅ ENSAM",
        "TRYCK 3 ÄR OK", "DET ÄR ETT TEST", "TRYCK FÖR GLASS",
    };

    protected override void Start()
    {
        Title = "RÖR INGENTING";
        Duration = 3.8;
        TimeoutWins = true;
        Grace = 0.5;
    }

    protected override void OnInput(int b) => Lose("DU RÖRDE DEN. VARFÖR ÄR DU SÅHÄR?");

    public override void Draw(Retro r)
    {
        int i = (int)(T / 0.55) % Lines.Length;
        int wob = (int)(Math.Sin(T * 17) * 6);
        r.Center(50, "RÖR INGEN KNAPP!", Pal.Yellow, 2);
        r.Rect(110 + wob, 78, 100, 50, Pal.Red);
        r.Frame(110 + wob, 78, 100, 50, Pal.White, 2);
        r.Center(98, Lines[i], Pal.White, 1, true, wob);
        r.Center(146, "OCH INTE MOSKNAPPEN HELLER.", Pal.LightGray);
    }
}

// =====================================================================

sealed class Mash : Minigame
{
    const int Need = 20;
    int hits;

    protected override void Start()
    {
        Title = "MOSA!!!";
        Duration = 3.5;
        Grace = 0;
    }

    protected override void OnInput(int b)
    {
        hits++;
        A.Beep(400 + hits * 30, 0.03);
        if (hits >= Need) Win("DINA FINGRAR HATAR DIG NU.");
    }

    public override void Draw(Retro r)
    {
        r.Center(52, $"{Need} TRYCK. NU.", Pal.White, 2);
        r.Center(80, hits.ToString(), Pal.Yellow, 6);
        r.Rect(40, 136, 240, 12, Pal.DarkGray);
        r.Rect(40, 136, 240 * Math.Min(hits, Need) / Need, 12, Pal.LightGreen);
        r.Frame(40, 136, 240, 12, Pal.White);
        r.Center(154, "VILKEN KNAPP SOM HELST", Pal.LightGray);
    }
}

// =====================================================================

sealed class Languages : Minigame
{
    static readonly (string lang, string[] words)[] Langs =
    {
        ("SVENSKA", new[] { "ETT", "TVÅ", "TRE", "FYRA" }),
        ("TYSKA", new[] { "EINS", "ZWEI", "DREI", "VIER" }),
        ("SPANSKA", new[] { "UNO", "DOS", "TRES", "CUATRO" }),
        ("FINSKA", new[] { "YKSI", "KAKSI", "KOLME", "NELJÄ" }),
        ("JAPANSKA", new[] { "ICHI", "NI", "SAN", "SHI" }),
        ("BINÄRA", new[] { "1", "10", "11", "100" }),
        ("ROMERSKA", new[] { "I", "II", "III", "IV" }),
    };
    int round, n, langIdx;
    const int Rounds = 3;

    protected override void Start()
    {
        Title = "SPRÅKKURS";
        Duration = 6.5;
        Next();
    }

    void Next() { langIdx = R.Next(Langs.Length); n = R.Next(1, 5); }

    protected override void OnInput(int b)
    {
        if (b == 0) return;
        if (b != n) { Lose($"{Langs[langIdx].words[n - 1]} BETYDER {n} PÅ {Langs[langIdx].lang}. ALLA VET DET."); return; }
        A.Beep(700 + round * 150, 0.06);
        if (++round >= Rounds) Win("DU ÄR NU FLERSPRÅKIG.");
        else Next();
    }

    public override void Draw(Retro r)
    {
        r.Center(52, $"TRYCK PÅ KNAPP:   ({round + 1}/{Rounds})", Pal.White);
        r.Center(78, Langs[langIdx].words[n - 1], Pal.Yellow, 4);
        r.Center(124, "1   2   3   4", Pal.LightGray, 2);
    }
}

// =====================================================================

sealed class Updater : Minigame
{
    const int Need = 15;
    int hits;
    double doneAt = -1;

    protected override void Start()
    {
        Title = "OBLIGATORISK UPPDATERING";
        Duration = 5;
        Grace = 0;
    }

    public override void Update(double dt)
    {
        if (doneAt >= 0 && T - doneAt > 1.0) Win("KNAPPDRIVRUTIN 2.0 INSTALLERAD. INGET ÄR BÄTTRE.");
    }

    protected override void OnInput(int b)
    {
        if (doneAt >= 0) return;
        hits++;
        A.Beep(200 + hits * 40, 0.03);
        if (hits >= Need) { doneAt = T; A.Noise(0.5); }
    }

    public override void Draw(Retro r)
    {
        if (doneAt >= 0)
        {
            r.Rect(0, 40, Retro.Width, 150, Pal.Black);
            r.Center(90, "STARTAR OM...", Pal.LightGray, 2);
            r.Center(116, "STÄNG INTE AV DATORN. ELLER GÖR DET.", Pal.DarkGray);
            return;
        }
        r.Rect(30, 50, 260, 110, Pal.Blue);
        r.Frame(30, 50, 260, 110, Pal.White);
        r.Center(60, "KNAPPDRIVRUTIN 2.0", Pal.White, 2);
        r.Center(82, "MOSA FÖR ATT INSTALLERA.", Pal.White);
        r.Rect(50, 100, 220, 14, Pal.Black);
        int segs = 22 * Math.Min(hits, Need) / Need;
        for (int i = 0; i < segs; i++) r.Rect(52 + i * 10, 102, 8, 10, Pal.LightCyan);
        int pct = Math.Min(99, hits * 100 / Need);
        r.Center(124, $"{pct}% ... TID KVAR: {(Need - hits) * 7} MINUTER", Pal.White);
        r.Center(142, "TIPS: DET GÅR INTE FORTARE.", Pal.LightGray);
    }
}

// =====================================================================

sealed class Logic : Minigame
{
    string prompt;
    int answer;

    protected override void Start()
    {
        Title = "LOGIK";
        Duration = 5;
        answer = R.Next(1, 5);
        var others = Enumerable.Range(1, 4).Where(x => x != answer).OrderBy(_ => R.Next()).ToArray();
        prompt = R.Next(3) switch
        {
            0 => $"TRYCK PÅ KNAPPEN SOM INTE ÄR {others[0]}, {others[1]} ELLER {others[2]}.",
            1 => $"TRYCK INTE PÅ NÅGON ANNAN KNAPP ÄN {answer}.",
            _ => $"TRYCK INTE INTE PÅ {answer}. INTE {others[0]}.",
        };
    }

    protected override void OnInput(int b)
    {
        if (b == 0) { Lose("MOSKNAPPEN VAR INTE ETT ALTERNATIV. ELLER VAR DEN?"); return; }
        if (b == answer) Win("LOGISKT."); else Lose($"SVARET VAR {answer}. DET VAR JU UPPENBART.");
    }

    public override void Draw(Retro r)
    {
        r.Paragraph(62, prompt, Pal.White, 26, 2);
        r.Center(140, "1   2   3   4", Pal.LightGray, 2);
    }
}

// =====================================================================

/// <summary>Vilket tryck är du på? (räknaren har kanske varit trasig, eller på romerska)</summary>
sealed class PressQuiz : Minigame
{
    readonly bool afterBlackout;
    int correctValue;
    int[] values;
    int right = -1, wrong = -1;

    public PressQuiz(bool afterBlackout = false) { this.afterBlackout = afterBlackout; }

    protected override void Start()
    {
        Title = afterBlackout ? "RÄKNAREN ÄR TILLBAKA FRÅN LUNCH" : "RÄKNEKONTROLL";
        Duration = 5;
        correctValue = G.Presses;
        var set = new HashSet<int> { correctValue };
        int[] deltas = { 1, 2, 3, 4, 5, 7, 10 };
        while (set.Count < 4)
        {
            int v = correctValue + deltas[R.Next(deltas.Length)] * (R.Next(2) == 0 ? -1 : 1);
            if (v >= 0) set.Add(v);
        }
        values = set.OrderBy(_ => R.Next()).ToArray();
    }

    protected override void OnInput(int b)
    {
        if (b == 0) return;
        int i = b - 1;
        right = Array.IndexOf(values, correctValue);
        if (values[i] == correctValue) Win("DU KAN RÄKNA! GRATTIS TILL FÖRSTA KLASS.");
        else { wrong = i; Lose($"DU VAR PÅ {correctValue}. INTE {values[i]}. RÄKNA BÄTTRE."); }
    }

    public override void Draw(Retro r)
    {
        r.Center(50, "VILKET TRYCK", Pal.White, 2);
        r.Center(68, "ÄR DU PÅ?", Pal.White, 2);
        if (afterBlackout) r.Center(88, "(DU RÄKNADE SJÄLV, VA?)", Pal.LightGray);
        Options(r, 104, values.Select(v => v.ToString()).ToArray(), right, wrong);
    }
}

// =====================================================================

/// <summary>Sekvensen som visades medan du mosade. Nu ska den knappas in.</summary>
sealed class Recall : Minigame
{
    readonly int[] seq;
    readonly List<int> typed = new();

    public Recall(int[] seq) { this.seq = seq; }

    protected override void Start()
    {
        Title = "VAD VAR SEKVENSEN?";
        Duration = 3 + seq.Length * 0.8;
    }

    protected override void OnInput(int b)
    {
        if (b == 0) return;
        typed.Add(b);
        if (b != seq[typed.Count - 1]) { Lose($"DEN VAR {string.Join("-", seq)}. DEN STOD DÄR JU."); return; }
        A.Beep(300 + b * 120, 0.08);
        if (typed.Count >= seq.Length) Win("WOW. DU KOMMER IHÅG SAKER.");
    }

    public override void Draw(Retro r)
    {
        r.Center(52, "MINNS DU SEKVENSEN", Pal.White, 2);
        r.Center(70, "SOM VISADES NYSS?", Pal.White, 2);
        for (int i = 0; i < seq.Length; i++)
        {
            int x = 160 - seq.Length * 18 + i * 36;
            r.Frame(x, 96, 28, 28, Pal.White);
            if (i < typed.Count) Badge(r, x + 8, 104, typed[i]);
            else r.Text(x + 11, 107, "?", Pal.LightGray);
        }
        r.Center(140, "1  2  3  4", Pal.LightGray, 2);
    }
}
