using System.Globalization;

namespace Panikknappen95;

enum State { Title, Eula, Countdown, Play, Popup, Minigame, MiniResult, Confirm, End }
enum Pop { Lag, Clippy, Bsod, Cookies, Ad }

/// <summary>
/// PANIKKNAPPEN 95. Tryck 100 gånger på 30 sekunder.
/// Det låter lätt. Spelet gör allt det kan för att det inte ska vara det.
/// </summary>
sealed class Game
{
    public const int Target = 100;
    public const double TotalTime = 30;

    public readonly Random Rng = new();
    public readonly Audio Audio;
    public State S = State.Title;
    double st;             // tid i nuvarande tillstånd
    double clock;          // total tid, för animationer

    // ---------- spelomgång ----------
    int presses;
    double timeLeft;
    double playTime;
    int nextMini;
    double nextEvent;
    double reverseUntil = -1;
    Minigame mini;
    int lastMini = -1;
    readonly List<int> miniBag = new();

    // visning som byter format för att förvirra
    int counterMode, timerMode, counterFuzz;
    double nextCounterMode, nextTimerMode;

    // popup
    Pop pop;
    string popMsg;
    double popReplyAt = -1;
    double popDuration;

    // bekräftelse vid 100
    int confirmStage;

    // titelskärm / villkor
    int titleStep;
    string titleMsg = "";
    int eulaPresses;
    string eulaMsg = "";

    // slut
    bool won;
    double best = -1;
    bool newRecord;

    // statistik
    int miniWon, miniTotal, popups, lags, penalties, totalPresses, lostPresses;

    // effekter
    public double Shake;
    readonly List<(string text, Color color, double until)> toasts = new();
    string taunt = "";
    double tauntUntil;

    public string Status = "";
    public string WindowTitle = "PANIKKNAPPEN 95";
    public double Progress => presses / (double)Target;
    public int Presses => presses;
    public int SimonPlays;

    // räknaren på lunch / sekvens att memorera mitt i mosandet
    int blackoutUntilTotal = -1;
    int[] memSeq;
    double memShowUntil = -1;
    int memRecallAtTotal = -1;
    bool Blackout => blackoutUntilTotal >= 0;

    static readonly string RecordFile = Path.Combine(AppContext.BaseDirectory, "rekord.txt");

    public Game(Audio audio)
    {
        Audio = audio;
        try { if (File.Exists(RecordFile)) best = double.Parse(File.ReadAllText(RecordFile), CultureInfo.InvariantCulture); } catch { }
    }

    static string F(double v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture).Replace('.', ',');

    void Go(State s) { S = s; st = 0; }

    void Toast(string text, Color c, double sec = 1.4)
    {
        toasts.Add((text, c, clock + sec));
        if (toasts.Count > 4) toasts.RemoveAt(0);
    }

    // =================================================================
    // INPUT
    // =================================================================

    public void Input(int b)
    {
        switch (S)
        {
            case State.Title: TitleInput(b); break;
            case State.Eula: EulaInput(b); break;
            case State.Play: Press(b); break;
            case State.Popup: PopupInput(b); break;
            case State.Minigame: mini.Press(b); break;
            case State.Confirm: ConfirmInput(b); break;
            case State.End:
                if (st > 1.6) { Go(State.Title); titleStep = 0; titleMsg = ""; }
                break;
        }
    }

    void TitleInput(int b)
    {
        if (titleStep == 0)
        {
            if (b != 3) { titleMsg = b == 0 ? "DET DÄR ÄR MOSKNAPPEN. INTE 3." : $"DET DÄR VAR {b}. INTE 3."; Audio.Error(); return; }
            if (Rng.Next(2) == 0) { titleStep = 1; titleMsg = "HAHA NEJ. TRYCK PÅ 1."; Audio.Popup(); return; }
        }
        else if (b != 1) { titleMsg = $"1. INTE {(b == 0 ? "MOSKNAPPEN" : b.ToString())}. ETT."; Audio.Error(); return; }
        eulaPresses = 0;
        eulaMsg = "";
        Audio.Good();
        Go(State.Eula);
    }

    static readonly string[] Terms =
    {
        "1. SPELET ÄR DUMT. DU GODKÄNNER ATT DET ÄR DUMT.",
        "2. ALLA TRYCK TILLHÖR PANIKKNAPPEN AB.",
        "3. DIN MORMOR ÄR SNABBARE ÄN DIG.",
        "4. VI SPARAR INGA DATA. VI SPARAR KÄNSLOR.",
        "5. KLOCKAN ÄR PAUSAD UNDER MINIGAMES. NÄSTAN.",
        "6. TRYCK INTE FÖR HÅRT. ELLER GÖR DET.",
        "7. SPELET KAN INNEHÅLLA SPÅR AV NÖTTER.",
        "8. RÄTTEN ATT VINNA FÖRBEHÅLLES.",
        "9. DESSA VILLKOR KAN ÄNDRAS. DE HAR ÄNDRATS.",
        "10. GENOM ATT LÄSA DETTA HAR DU FÖRLORAT 4 S.",
        "11. INGEN ÅNGERRÄTT. INGEN ÅNGERKNAPP.",
        "12. SLUT PÅ VILLKOREN. ELLER?",
    };
    const int EulaNeed = 6;

    void EulaInput(int b)
    {
        if (eulaPresses < EulaNeed) { eulaPresses++; Audio.Beep(300 + eulaPresses * 60, 0.04); return; }
        if (b == 1 || b == 2) { Audio.Good(); StartRun(); }
        else { eulaMsg = "FEL. DET FANNS BARA JA."; Audio.Error(); }
    }

    void StartRun()
    {
        presses = 0;
        timeLeft = TotalTime;
        playTime = 0;
        nextMini = Rng.Next(11, 16);
        nextEvent = 2.5;
        reverseUntil = -1;
        miniWon = miniTotal = popups = lags = penalties = totalPresses = lostPresses = 0;
        counterMode = timerMode = 0;
        nextCounterMode = 3; nextTimerMode = 4;
        SimonPlays = 0;
        blackoutUntilTotal = -1; memSeq = null; memShowUntil = -1; memRecallAtTotal = -1;
        toasts.Clear();
        Go(State.Countdown);
    }

    void Press(int b)
    {
        bool reverse = playTime < reverseUntil;
        int d = reverse && b == 0 ? -1 : 1;
        presses = Math.Max(0, presses + d);
        totalPresses++;
        if (d < 0) { lostPresses++; Audio.Beep(120, 0.04); } else Audio.Press();
        Shake = Math.Max(Shake, 1);

        if (presses >= Target) { presses = Target; blackoutUntilTotal = -1; confirmStage = 0; Audio.Alarm(); Go(State.Confirm); return; }
        if (Blackout && totalPresses >= blackoutUntilTotal)
        {
            blackoutUntilTotal = -1;
            StartMini(new PressQuiz(true));
            return;
        }
        if (memRecallAtTotal >= 0 && totalPresses >= memRecallAtTotal && playTime >= memShowUntil)
        {
            memRecallAtTotal = -1;
            StartMini(new Recall(memSeq));
            return;
        }
        if (presses >= nextMini) StartMini();
    }

    // =================================================================
    // MINIGAMES
    // =================================================================

    static readonly Func<Minigame>[] Minis =
    {
        () => new Captcha(), () => new Mathy(), () => new Simon(), () => new Reaction(),
        () => new DontTouch(), () => new Mash(), () => new Languages(), () => new Updater(), () => new Logic(),
        () => new PressQuiz(), () => new Simon(),
    };

    void StartMini(Minigame forced = null)
    {
        if (forced != null) { mini = forced; mini.Begin(this); miniTotal++; Audio.Alarm(); Go(State.Minigame); return; }
        if (miniBag.Count == 0)
        {
            miniBag.AddRange(Enumerable.Range(0, Minis.Length).OrderBy(_ => Rng.Next()));
            if (miniBag[0] == lastMini) miniBag.Reverse();
        }
        lastMini = miniBag[0];
        miniBag.RemoveAt(0);
        mini = Minis[lastMini]();
        mini.Begin(this);
        miniTotal++;
        Audio.Alarm();
        Go(State.Minigame);
    }

    void FinishMini()
    {
        if (mini.Result == true)
        {
            miniWon++;
            Audio.Good();
        }
        else
        {
            int lost = Math.Min(10, presses);
            presses -= lost;
            lostPresses += lost;
            penalties++;
            Audio.Bad();
            Shake = 6;
        }
        Go(State.MiniResult);
    }

    // =================================================================
    // DUMMA HÄNDELSER
    // =================================================================

    static readonly string[] Taunts =
    {
        "MIN MORMOR TRYCKER SNABBARE", "DU TRYCKER SOM EN PANDA", "HAR DU TESTAT ATT TRYCKA FORTARE?",
        "FINGRARNA ÄR VÄL INTE TRÖTTA?", "BEEP BEEP. DET VAR JAG.", "VET DU ENS VAD DU GÖR?",
        "DET HÄR ÄR DITT LIV NU", "100 ÄR INTE SÅ MÅNGA", "ÄR DET HÄR DITT BÄSTA?", "TICK TACK TICK TACK",
    };

    void TriggerEvent()
    {
        int r = Rng.Next(100);
        bool canSpecial = !Blackout && memRecallAtTotal < 0 && presses < 85;
        if (r < 17) OpenPopup(Pop.Lag);
        else if (r < 28) OpenPopup(Pop.Clippy);
        else if (r < 36) OpenPopup(Pop.Bsod);
        else if (r < 44) OpenPopup(Pop.Cookies);
        else if (r < 50) OpenPopup(Pop.Ad);
        else if (r < 61 && canSpecial)
        {
            blackoutUntilTotal = totalPresses + Rng.Next(7, 13);
            Toast("RÄKNAREN GÅR PÅ LUNCH. RÄKNA SJÄLV!", Pal.LightCyan, 2.5);
            Toast("DU FÅR EN FRÅGA SENARE.", Pal.LightCyan, 2.5);
            Audio.Alarm();
        }
        else if (r < 72 && canSpecial)
        {
            int len = Rng.Next(3, 6);
            memSeq = Enumerable.Range(0, len).Select(_ => Rng.Next(1, 5)).ToArray();
            memShowUntil = playTime + 1.0 + len * 0.45;
            memRecallAtTotal = totalPresses + Rng.Next(8, 14);
            Audio.Alarm();
        }
        else if (r < 80)
        {
            int n = Math.Min(presses, Rng.Next(2, 8));
            presses -= n; lostPresses += n;
            Toast($"KOSMISK STRÅLNING FLIPPADE EN BIT: -{n}", Pal.LightMagenta, 2);
            Audio.Noise(0.25);
            Shake = 4;
        }
        else if (r < 90)
        {
            reverseUntil = playTime + 3.5;
            Toast("BAKLÄNGESLÄGE! MOSKNAPPEN DRAR AV!", Pal.Yellow, 2);
            Toast("ANVÄND 1-4 I STÄLLET!", Pal.Yellow, 2);
            Audio.Alarm();
        }
        else
        {
            taunt = Taunts[Rng.Next(Taunts.Length)];
            tauntUntil = clock + 2;
            Audio.Beep(180, 0.15);
        }
        nextEvent = playTime + 2.3 + Rng.NextDouble() * 2.2;
    }

    void OpenPopup(Pop p)
    {
        pop = p;
        popReplyAt = -1;
        popMsg = "";
        popups++;
        switch (p)
        {
            case Pop.Lag: popDuration = 0.5 + Rng.NextDouble() * 0.5; lags++; WindowTitle = "PANIKKNAPPEN 95 (SVARAR INTE)"; break;
            case Pop.Ad: popDuration = 2.0; Audio.Popup(); break;
            default: popDuration = 999; Audio.Popup(); break;
        }
        Go(State.Popup);
    }

    void ClosePopup()
    {
        WindowTitle = "PANIKKNAPPEN 95";
        Go(State.Play);
    }

    void PopupInput(int b)
    {
        if (popReplyAt >= 0) return;
        switch (pop)
        {
            case Pop.Clippy:
                if (b == 1) Reply("TOPPEN! MITT TIPS: TRYCK SNABBARE.");
                else if (b == 2) Reply("SYND. JAG HJÄLPER DIG ÄNDÅ: TRYCK SNABBARE.");
                else { popMsg = "JAG FÖRSTOD INTE. 1 ELLER 2. ÄR DU EN ROBOT?"; Audio.Error(); }
                break;
            case Pop.Bsod:
                if (b == 3) { Audio.Good(); ClosePopup(); }
                else { popMsg = "FEL KNAPP. DET STÅR 3. LÄS."; Audio.Error(); Shake = 3; }
                break;
            case Pop.Cookies:
                if (b >= 1) { Toast($"KAKOR GODKÄNDA ({b} AV 4 LIKADANA SVAR)", Pal.Yellow); Audio.Good(); ClosePopup(); }
                else { popMsg = "MOSKNAPPEN KAN INTE GODKÄNNA KAKOR. DEN ÄR ALLERGISK."; Audio.Error(); }
                break;
        }
    }

    void Reply(string msg) { popMsg = msg; popReplyAt = st; Audio.Beep(900, 0.05); }

    // =================================================================
    // BEKRÄFTELSE VID 100
    // =================================================================

    void ConfirmInput(int b)
    {
        if (st < 0.3) return;
        int want = confirmStage == 0 ? 4 : 2;
        if (b == want)
        {
            if (confirmStage == 0) { confirmStage = 1; st = 0; Audio.Popup(); }
            else End(true);
            return;
        }
        ConfirmFail($"FEL KNAPP ({(b == 0 ? "MOS" : b.ToString())}). TILLBAKA TILL 90.");
    }

    void ConfirmFail(string msg)
    {
        lostPresses += presses - 90;
        presses = 90;
        penalties++;
        nextMini = 999; // inga fler minigames nu, du har lidit nog. typ.
        Toast(msg, Pal.LightRed, 2);
        Audio.Bad();
        Shake = 6;
        Go(State.Play);
    }

    // =================================================================
    // SLUT
    // =================================================================

    void End(bool w)
    {
        won = w;
        newRecord = false;
        Audio.MusicOn = false;
        if (w)
        {
            Audio.Fanfare();
            if (timeLeft > best)
            {
                best = timeLeft; newRecord = true;
                try { File.WriteAllText(RecordFile, best.ToString(CultureInfo.InvariantCulture)); } catch { }
            }
        }
        else Audio.Sad();
        WindowTitle = "PANIKKNAPPEN 95";
        Go(State.End);
    }

    // =================================================================
    // UPDATE
    // =================================================================

    static readonly (string text, double dur)[] Countdown =
    {
        ("3", 0.6), ("2", 0.6), ("1", 0.6), ("0,5", 0.35), ("0,25", 0.25), ("0,125", 0.18), ("KÖR!!!", 0.45),
    };
    int lastCountdownStep = -1, lastTickSecond = -1;

    public void Update(double dt)
    {
        st += dt;
        clock += dt;
        Shake = Math.Max(0, Shake - dt * 14);
        toasts.RemoveAll(t => t.until < clock);

        bool running = S is State.Play or State.Popup or State.Minigame or State.MiniResult or State.Confirm;
        Audio.MusicOn = running || S == State.Countdown || S == State.Title;
        if (running)
        {
            double frac = 1 - Math.Clamp(timeLeft / TotalTime, 0, 1);
            Audio.MusicSpeed = 1 + frac * 1.6;
            Audio.MusicTranspose = timeLeft < 10 ? (int)(10 - timeLeft) : 0; // tonen stiger. för stressen.
        }
        else
        {
            Audio.MusicSpeed = S == State.Title ? 0.7 : 1;
            Audio.MusicTranspose = 0;
        }

        switch (S)
        {
            case State.Countdown:
            {
                double t = st; int step = 0;
                while (step < Countdown.Length && t >= Countdown[step].dur) { t -= Countdown[step].dur; step++; }
                if (step >= Countdown.Length) { lastCountdownStep = -1; Go(State.Play); break; }
                if (step != lastCountdownStep) { lastCountdownStep = step; Audio.Beep(step == Countdown.Length - 1 ? 1200 : 600, 0.1); }
                break;
            }
            case State.Play:
                timeLeft -= dt;
                playTime += dt;
                if (playTime >= nextEvent) TriggerEvent();
                RotateDisplays();
                break;
            case State.Popup:
                timeLeft -= dt; // popuper stjäl riktig tid
                if (st >= popDuration) ClosePopup();
                if (popReplyAt >= 0 && st - popReplyAt > 1.0) ClosePopup();
                break;
            case State.Minigame:
                timeLeft -= dt * 0.1; // "pausad"
                mini.T += dt;
                mini.Update(dt);
                if (mini.Result == null && mini.T >= mini.Duration)
                {
                    if (mini.TimeoutWins) mini.Result = true;
                    else { mini.Result = false; mini.ResultText ??= "FÖR SEGT. EN SNIGEL HADE HUNNIT."; }
                }
                if (mini.Result != null) FinishMini();
                break;
            case State.MiniResult:
                timeLeft -= dt * 0.1;
                if (st > 1.1)
                {
                    nextMini = presses + Rng.Next(11, 17);
                    if (nextMini >= Target - 3) nextMini = 999;
                    Go(State.Play);
                }
                break;
            case State.Confirm:
                timeLeft -= dt;
                if (st > 2.3) ConfirmFail("FÖR SEGT ATT BEKRÄFTA. TILLBAKA TILL 90.");
                break;
        }

        if (running)
        {
            int sec = (int)Math.Ceiling(timeLeft);
            if (sec != lastTickSecond && sec <= 5 && sec >= 0) { lastTickSecond = sec; Audio.Tick(); }
            if (timeLeft <= 0 && S != State.End) { timeLeft = 0; End(false); }
        }
    }

    void RotateDisplays()
    {
        if (playTime >= nextCounterMode)
        {
            counterMode = Rng.Next(100) < 45 ? 0 : Rng.Next(1, 6);
            counterFuzz = Rng.Next(-4, 5);
            nextCounterMode = playTime + 2.2 + Rng.NextDouble() * 2;
        }
        if (playTime >= nextTimerMode)
        {
            timerMode = Rng.Next(100) < 50 ? 0 : Rng.Next(1, 5);
            nextTimerMode = playTime + 2.5 + Rng.NextDouble() * 2.5;
        }
    }

    string CounterText()
    {
        int n = presses;
        return counterMode switch
        {
            1 => $"{Roman(n)}/C",
            2 => "0B" + Convert.ToString(n, 2),
            3 => $"0X{n:X}/0X64",
            4 => $"TYP {Math.Max(0, n + counterFuzz)}",
            5 => $"{n},000001%",
            _ => $"{n}/{Target}",
        };
    }

    string TimerText()
    {
        double t = Math.Max(0, timeLeft);
        return timerMode switch
        {
            1 => $"{F(t * 1000, "0")} MS",
            2 => $"{F(t / 60, "0.000")} MIN",
            3 => $"{F(t * 60, "0")} BILDRUTOR",
            4 => t > 10 ? "TILLRÄCKLIGT" : "INTE MYCKET",
            _ => $"{F(t, "0.0")} S",
        };
    }

    static string Roman(int n)
    {
        if (n == 0) return "NULLA";
        var map = new[] { (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") };
        var s = "";
        foreach (var (v, r) in map) while (n >= v) { s += r; n -= v; }
        return s;
    }

    // =================================================================
    // RITA
    // =================================================================

    public void Draw(Retro r)
    {
        switch (S)
        {
            case State.Title: DrawTitle(r); break;
            case State.Eula: DrawEula(r); break;
            case State.Countdown: DrawCountdown(r); break;
            case State.Play: DrawPlay(r); break;
            case State.Popup: DrawPlay(r); DrawPopup(r); break;
            case State.Minigame: DrawMini(r); break;
            case State.MiniResult: DrawMini(r); DrawMiniResult(r); break;
            case State.Confirm: DrawPlay(r); DrawConfirm(r); break;
            case State.End: DrawEnd(r); break;
        }
        DrawToasts(r);
    }

    void Background(Retro r, Color a, Color b)
    {
        r.Clear(a);
        int off = (int)(clock * 20) % 16;
        for (int x = -16 + off; x < Retro.Width; x += 16) r.Rect(x, 0, 1, Retro.Height, b);
        for (int y = -16 + off; y < Retro.Height; y += 16) r.Rect(0, y, Retro.Width, 1, b);
    }

    void StatusLine(Retro r)
    {
        r.Rect(0, 190, Retro.Width, 10, Pal.LightGray);
        r.Text(2, 191, Status, Pal.Black);
        r.Text(Retro.Width - 6 * 12 - 2, 191, "M=LJUD ESC", Pal.DarkGray);
    }

    void DrawTitle(Retro r)
    {
        Background(r, Pal.Blue, Pal.Black);
        string a = "PANIK", b = "KNAPPEN 95";
        for (int i = 0; i < a.Length; i++)
        {
            var c = Pal.Bright[(i + (int)(clock * 8)) % Pal.Bright.Length];
            int wob = (int)(Math.Sin(clock * 6 + i) * 3);
            r.TextShadow(160 - PixelFont.Measure(a, 5) / 2 + i * PixelFont.Advance * 5, 18 + wob, a[i].ToString(), c, 5);
        }
        r.Center(60, b, Pal.Yellow, 3);
        r.Center(88, "100 TRYCK. 30 SEKUNDER. HUR SVÅRT KAN DET VARA?", Pal.White);
        r.Center(98, "(MYCKET.)", Pal.LightGray);
        if ((int)(clock * 2.5) % 2 == 0)
            r.Center(122, titleStep == 0 ? "TRYCK PÅ KNAPP 3 FÖR ATT STARTA" : "TRYCK PÅ KNAPP 1", Pal.LightCyan, 1);
        if (titleMsg.Length > 0) r.Center(136, titleMsg, Pal.LightRed);
        r.Center(156, best >= 0 ? $"REKORD: {F(best, "0.0")} S KVAR" : "REKORD: INGEN HAR KLARAT DET. ÄN.", Pal.LightGray);
        r.Center(168, "(C) 1995 PANIKKNAPPEN AB. INGA RÄTTIGHETER.", Pal.DarkGray);
        StatusLine(r);
    }

    void DrawEula(Retro r)
    {
        Background(r, Pal.Cyan, Pal.Blue);
        r.Window(12, 10, 296, 172, "ANVÄNDARVILLKOR.TXT (UPPDATERADE)", Pal.Blue, Pal.White);
        int first = Math.Min(eulaPresses, Terms.Length - 8);
        for (int i = 0; i < 8; i++)
        {
            var line = Terms[first + i];
            r.Text(20, 30 + i * 12, line.Length > 46 ? line[..46] : line, Pal.Black);
        }
        r.Rect(300, 28, 4, 100, Pal.LightGray);
        r.Rect(300, 28 + eulaPresses * 100 / (EulaNeed + 2), 4, 16, Pal.DarkGray);
        if (eulaPresses < EulaNeed)
            r.Center(140, $"MOSA FÖR ATT SCROLLA ({eulaPresses}/{EulaNeed})", Pal.Blue);
        else
        {
            r.Center(136, "GODKÄNNER DU?", Pal.Black);
            Minigame.Badge(r, 92, 150, 1); r.Text(106, 152, "JA", Pal.Black);
            Minigame.Badge(r, 182, 150, 2); r.Text(196, 152, "JA", Pal.Black);
        }
        if (eulaMsg.Length > 0) r.Center(168, eulaMsg, Pal.Red, 1, false);
        StatusLine(r);
    }

    void DrawCountdown(Retro r)
    {
        Background(r, Pal.Black, Pal.DarkGray);
        double t = st; int step = 0;
        while (step < Countdown.Length - 1 && t >= Countdown[step].dur) { t -= Countdown[step].dur; step++; }
        r.Center(70, Countdown[step].text, Pal.Bright[step % Pal.Bright.Length], 6);
        r.Center(140, "MOSA VILKEN KNAPP SOM HELST", Pal.White);
    }

    void DrawPlay(Retro r)
    {
        bool reverse = playTime < reverseUntil;
        bool panic = timeLeft < 8;
        var bg = panic && (int)(clock * 4) % 2 == 0 ? Pal.Red : reverse ? Pal.Magenta : Pal.Blue;
        Background(r, bg, Pal.Black);

        r.Rect(0, 0, Retro.Width, 12, Pal.LightGray);
        r.Text(3, 3, "PANIKKNAPPEN 95", Pal.Black);
        r.Text(Retro.Width - PixelFont.Measure("ARKIV REDIGERA HJÄLP", 1) - 4, 3, "ARKIV REDIGERA HJÄLP", Pal.DarkGray);

        r.Text(10, 18, "TID KVAR", Pal.LightGray);
        r.TextShadow(10, 28, TimerText(), timeLeft < 5 ? Pal.LightRed : Pal.Yellow, 2);
        r.Text(Retro.Width - PixelFont.Measure("TRYCK", 1) - 10, 18, "TRYCK", Pal.LightGray);
        var ct = Blackout ? "???" : CounterText();
        r.TextShadow(Retro.Width - PixelFont.Measure(ct, 2) - 10, 28, ct, Pal.White, 2);

        // progressbaren
        int shown = Blackout ? 0 : counterMode == 4 ? Math.Clamp(presses + counterFuzz, 0, Target) : presses;
        r.Rect(14, 52, 292, 26, Pal.Black);
        r.Frame(14, 52, 292, 26, Pal.White);
        int segs = 36 * shown / Target;
        for (int i = 0; i < segs; i++)
        {
            var c = i < 12 ? Pal.LightGreen : i < 26 ? Pal.Yellow : Pal.LightRed;
            r.Rect(18 + i * 8, 56, 6, 18, c);
        }
        if (Blackout)
        {
            r.Center(60, "RÄKNAREN ÄR PÅ LUNCH", Pal.LightCyan);
            r.Center(84, "RÄKNA SJÄLV!", Pal.LightCyan);
        }
        else r.Center(84, $"{presses}%", Pal.White);

        bool memorize = playTime < memShowUntil;
        string big = memorize ? "" : reverse ? "BAKLÄNGES!" : clock < tauntUntil ? "" : panic ? "SKYNDA!!!" : "MOSA!!";
        if (big.Length > 0 && (int)(clock * 5) % 2 == 0) r.Center(100, big, reverse ? Pal.Yellow : Pal.White, 3);
        if (!memorize && clock < tauntUntil) r.Paragraph(102, taunt, Pal.LightCyan, 26, 2);
        if (memorize)
        {
            int w = memSeq.Length * 30 + 20;
            r.Rect(160 - w / 2, 96, w, 50, Pal.Black);
            r.Frame(160 - w / 2, 96, w, 50, Pal.Yellow, 2);
            r.Center(100, "MEMORERA! (FORTSÄTT MOSA)", Pal.Yellow);
            for (int i = 0; i < memSeq.Length; i++)
            {
                int x = 160 - memSeq.Length * 15 + i * 30;
                r.Rect(x, 112, 24, 24, Minigame.KeyColors[memSeq[i]]);
                r.Frame(x, 112, 24, 24, Pal.White);
                r.Text(x + 7, 117, memSeq[i].ToString(), Pal.Black, 2);
            }
        }
        if (reverse) r.Center(128, "MOSKNAPPEN DRAR AV. TRYCK 1-4!", Pal.Yellow);
        r.Center(178, $"NÄSTA MINIGAME: {(nextMini > Target ? "ALDRIG (KANSKE)" : "SNART")}", Pal.LightGray);
        StatusLine(r);
    }

    void DrawPopup(Retro r)
    {
        switch (pop)
        {
            case Pop.Lag:
                r.Window(80, 70, 160, 50, "PANIKKNAPPEN 95 (SVARAR INTE)", Pal.DarkGray, Pal.LightGray);
                r.Center(90, "LAGG" + new string('.', (int)(st * 6) % 4), Pal.Black, 2, false);
                r.Center(108, "DINA TRYCK RÄKNAS INTE", Pal.DarkGray, 1, false);
                break;
            case Pop.Clippy:
                r.Window(30, 40, 260, 112, "PANIKASSISTENTEN", Pal.Blue, Pal.Yellow);
                // gem-gubben
                r.Rect(44, 64, 4, 40, Pal.DarkGray); r.Rect(44, 64, 18, 4, Pal.DarkGray); r.Rect(58, 64, 4, 34, Pal.DarkGray);
                r.Rect(50, 72, 4, 32, Pal.DarkGray); r.Rect(46, 76, 4, 4, Pal.Black); r.Rect(56, 76, 4, 4, Pal.Black);
                var lines = Retro.Wrap(popMsg.Length > 0 ? popMsg : "DET SER UT SOM ATT DU FÖRSÖKER TRYCKA PÅ EN KNAPP. VILL DU HA HJÄLP?", 33);
                for (int i = 0; i < lines.Count; i++) r.Text(76, 60 + i * 10, lines[i], Pal.Black);
                if (popReplyAt < 0)
                {
                    Minigame.Badge(r, 90, 128, 1); r.Text(104, 130, "JA", Pal.Black);
                    Minigame.Badge(r, 170, 128, 2); r.Text(184, 130, "NEJ", Pal.Black);
                }
                break;
            case Pop.Bsod:
                r.Rect(0, 0, Retro.Width, Retro.Height, Pal.Blue);
                r.Rect(120, 24, 80, 11, Pal.LightGray);
                r.Center(26, "KNAPPOS", Pal.Blue, 1, false);
                r.Paragraph(50, "ETT ALLVARLIGT FEL HAR INTRÄFFAT: 0X0000BUTT0N. KNAPPEN ÄR FÖR VARM.", Pal.White, 44);
                r.Paragraph(90, "TRYCK PÅ KNAPP 3 FÖR ATT KYLA NER DEN.", Pal.White, 44);
                r.Paragraph(110, "ALL TID DU FÖRLORAR NU ÄR DITT EGET FEL.", Pal.White, 44);
                if (popMsg.Length > 0) r.Center(140, popMsg, Pal.Yellow);
                if ((int)(clock * 2) % 2 == 0) r.Center(166, "_", Pal.White);
                break;
            case Pop.Cookies:
                r.Window(40, 46, 240, 104, "KAKOR", Pal.Brown, Pal.White);
                r.Paragraph(64, "VI ANVÄNDER KAKOR FÖR ATT GÖRA SPELET SÄMRE. VÄLJ:", Pal.Black, 36);
                Minigame.Options(r, 92, new[] { "GODKÄNN", "GODKÄNN", "GODKÄNN", "GODKÄNN" });
                if (popMsg.Length > 0) r.Center(146, popMsg, Pal.Red, 1, false);
                break;
            case Pop.Ad:
                r.Window(24, 30, 272, 130, "ANNONS", Pal.Magenta, Pal.Yellow);
                r.Center(52, "KÖP FLER KNAPPAR!", Pal.Red, 2, false);
                r.Center(74, "NU MED 10% FLER TRYCK PER TRYCK*", Pal.Black, 1, false);
                r.Rect(130, 88, 60, 40, Pal.Red); r.Frame(130, 88, 60, 40, Pal.Black, 2);
                r.Center(104, "KNAPP", Pal.White, 1, false);
                r.Center(134, $"HOPPA ÖVER OM {3 + (int)(st * 2)} S", Pal.DarkGray, 1, false);
                r.Center(146, "*GÄLLER EJ DIG", Pal.DarkGray, 1, false);
                break;
        }
    }

    void DrawMini(Retro r)
    {
        Background(r, Pal.Black, Pal.Magenta);
        r.Rect(0, 0, Retro.Width, 12, Pal.Magenta);
        r.Text(3, 3, "MINIGAME: " + mini.Title, Pal.White);
        double f = Math.Clamp(1 - mini.T / mini.Duration, 0, 1);
        r.Rect(8, 18, 304, 10, Pal.DarkGray);
        r.Rect(8, 18, (int)(304 * f), 10, f < 0.35 ? Pal.LightRed : Pal.Yellow);
        r.Frame(8, 18, 304, 10, Pal.White);
        r.Text(8, 32, $"HUVUDKLOCKAN: PAUSAD* ({F(Math.Max(0, timeLeft), "0.0")} S)", Pal.LightGray);
        mini.Draw(r);
        r.Text(8, 181, "*NÄSTAN PAUSAD. FEL = -10 TRYCK.", Pal.DarkGray);
    }

    void DrawMiniResult(Retro r)
    {
        bool ok = mini.Result == true;
        r.Rect(20, 60, 280, 76, Pal.Black);
        r.Frame(20, 60, 280, 76, ok ? Pal.LightGreen : Pal.LightRed, 2);
        r.Center(70, ok ? "KLARAT!" : "MISSLYCKADES!", ok ? Pal.LightGreen : Pal.LightRed, 3);
        r.Center(98, ok ? "BELÖNING: INGENTING" : "STRAFF: -10 TRYCK", Pal.White);
        if (!string.IsNullOrEmpty(mini.ResultText)) r.Paragraph(112, mini.ResultText, Pal.LightGray, 44);
    }

    void DrawConfirm(Retro r)
    {
        r.Window(30, 46, 260, 104, "BEKRÄFTA", Pal.Red, Pal.LightGray);
        if (confirmStage == 0)
        {
            r.Center(64, "100 TRYCK!", Pal.Red, 2, false);
            r.Center(88, "ÄR DU SÄKER? TRYCK PÅ KNAPP 4", Pal.Black, 1, false);
            r.Center(100, "FÖR ATT BEKRÄFTA.", Pal.Black, 1, false);
        }
        else
        {
            r.Center(64, "ÄR DU HELT SÄKER?", Pal.Red, 2, false);
            r.Center(88, "TRYCK PÅ KNAPP 2. DEN ANDRA 2:AN.", Pal.Black, 1, false);
            r.Center(100, "(DET FINNS BARA EN.)", Pal.DarkGray, 1, false);
        }
        double f = Math.Clamp(1 - st / 2.3, 0, 1);
        r.Rect(50, 122, (int)(220 * f), 8, Pal.Red);
        r.Frame(50, 122, 220, 8, Pal.Black);
        r.Center(136, "FEL KNAPP = TILLBAKA TILL 90", Pal.DarkGray, 1, false);
    }

    void DrawEnd(Retro r)
    {
        Background(r, won ? Pal.Green : Pal.Red, Pal.Black);
        if (won)
        {
            r.Center(14, "GRATTIS!", Pal.Yellow, 4);
            r.Center(50, "DU VANN: INGENTING", Pal.White, 2);
            r.Center(72, $"{F(timeLeft, "0.0")} S KVAR" + (newRecord ? "  NYTT REKORD!" : ""), Pal.LightCyan);
        }
        else
        {
            r.Center(14, "GAME OVER", Pal.Yellow, 4);
            r.Center(50, $"DU KOM TILL {presses}/{Target}", Pal.White, 2);
            r.Center(72, presses >= 90 ? "SÅ NÄRA. SÅ LÅNGT BORT." : "MIN MORMOR KLARADE 101.", Pal.LightCyan);
        }
        string[] stats =
        {
            $"MINIGAMES KLARADE: {miniWon}/{miniTotal}",
            $"POPUPER UTSTÅDDA: {popups}",
            $"LAGGSPIKAR: {lags}",
            $"TRYCK TOTALT: {totalPresses}",
            $"TRYCK SOM FÖRSVANN: {lostPresses}",
            $"STRAFF: {penalties}",
        };
        r.Rect(40, 88, 240, 70, Pal.Black);
        r.Frame(40, 88, 240, 70, Pal.White);
        for (int i = 0; i < stats.Length; i++) r.Text(50, 93 + i * 10, stats[i], Pal.White);
        if (st > 1.6 && (int)(clock * 2.5) % 2 == 0) r.Center(166, "TRYCK FÖR ATT LIDA IGEN", Pal.White);
        StatusLine(r);
    }

    void DrawToasts(Retro r)
    {
        int y = 140;
        foreach (var (text, color, _) in toasts)
        {
            int w = PixelFont.Measure(text, 1) + 10;
            int x = (Retro.Width - w) / 2;
            r.Rect(x, y, w, 12, Pal.Black);
            r.Frame(x, y, w, 12, color);
            r.Text(x + 5, y + 3, text, color);
            y += 14;
        }
    }
}
