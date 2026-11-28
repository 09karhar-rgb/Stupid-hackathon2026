using NAudio.Wave;

namespace Panikknappen95;

/// <summary>
/// En liten chiptune-synt. Spelar en irriterande slinga som går fortare och fortare,
/// plus pip för allt som händer. Byggd på NAudio så att musik och ljudeffekter kan låta samtidigt.
/// </summary>
sealed class Audio : ISampleProvider, IDisposable
{
    enum Wave { Square, Saw, Noise, Triangle }

    sealed class Voice
    {
        public double Freq, FreqEnd, Phase, Vol;
        public int Len, Pos;
        public Wave Wave;
    }

    const int Rate = 22050;
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(Rate, 1);

    readonly object sync = new();
    readonly List<Voice> voices = new();
    readonly Random rng = new();
    readonly WaveOutEvent output;

    public bool Muted;
    public bool MusicOn;
    /// <summary>1 = normalt tempo, 2 = dubbelt så irriterande.</summary>
    public double MusicSpeed = 1;
    public int MusicTranspose;

    // En egen, medvetet tjatig slinga. Halvtoner från A4, -99 = paus.
    static readonly int[] Melody =
    {
        0, 0, 12, 0, 7, -99, 10, 12,
        0, 0, 12, 0, 15, 14, 12, 10,
        3, 3, 15, 3, 10, -99, 13, 15,
        5, 5, 17, 5, 14, 12, 11, 7,
    };
    static readonly int[] Bass = { -24, -24, -17, -17, -21, -21, -19, -19 };

    double musicClock;
    int musicStep = -1;
    double leadPhase, bassPhase, leadFreq, bassFreq, leadEnv;

    public Audio()
    {
        try
        {
            output = new WaveOutEvent { DesiredLatency = 90, NumberOfBuffers = 3 };
            output.Init(this);
            output.Play();
        }
        catch
        {
            output = null; // ingen ljudenhet: spelet fungerar ändå, bara tystare (tyvärr)
        }
    }

    static double Hz(int semis) => 440.0 * Math.Pow(2, semis / 12.0);

    void Add(double f, double fEnd, double seconds, Wave w, double vol)
    {
        lock (sync)
        {
            if (voices.Count > 24) voices.RemoveAt(0);
            voices.Add(new Voice { Freq = f, FreqEnd = fEnd, Len = (int)(seconds * Rate), Wave = w, Vol = vol });
        }
    }

    void Later(int ms, Action a) => _ = Task.Delay(ms).ContinueWith(_ => a());

    // ---------- ljudeffekter ----------
    public void Press() => Add(500 + rng.Next(300), 300, 0.035, Wave.Square, 0.10);
    public void Good() { Add(880, 880, 0.07, Wave.Square, 0.16); Later(70, () => Add(1320, 1320, 0.12, Wave.Square, 0.16)); }
    public void Bad() { Add(220, 60, 0.45, Wave.Saw, 0.22); Add(110, 40, 0.45, Wave.Square, 0.12); }
    public void Alarm()
    {
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            Later(k * 110, () => Add(k % 2 == 0 ? 990 : 740, k % 2 == 0 ? 990 : 740, 0.09, Wave.Square, 0.15));
        }
    }
    public void Tick() => Add(1600, 1600, 0.025, Wave.Square, 0.10);
    public void Error() { Add(150, 150, 0.25, Wave.Square, 0.2); Later(260, () => Add(150, 150, 0.25, Wave.Square, 0.2)); }
    public void Noise(double sec = 0.3) => Add(1, 1, sec, Wave.Noise, 0.12);
    public void Popup() { Add(660, 1320, 0.1, Wave.Triangle, 0.2); }
    public void Fanfare()
    {
        int[] n = { 0, 4, 7, 12, 7, 12, 16, 24 };
        for (int i = 0; i < n.Length; i++) { int k = i; Later(k * 120, () => Add(Hz(n[k] + 3), Hz(n[k] + 3), 0.13, Wave.Square, 0.16)); }
    }
    public void Sad()
    {
        int[] n = { 7, 6, 5, 4, 3, 2, 1, -12 };
        for (int i = 0; i < n.Length; i++) { int k = i; Later(k * 180, () => Add(Hz(n[k] - 5), Hz(n[k] - 6), 0.2, Wave.Saw, 0.15)); }
    }
    public void Beep(double f, double sec = 0.06) => Add(f, f, sec, Wave.Square, 0.12);

    // ---------- syntes ----------
    public int Read(float[] buffer, int offset, int count)
    {
        lock (sync)
        {
            double stepLen = 0.115 / Math.Max(0.3, MusicSpeed);
            for (int n = 0; n < count; n++)
            {
                double s = 0;

                if (MusicOn)
                {
                    musicClock += 1.0 / Rate;
                    int step = (int)(musicClock / stepLen);
                    if (step != musicStep)
                    {
                        musicStep = step;
                        int note = Melody[step % Melody.Length];
                        if (note > -99) { leadFreq = Hz(note + MusicTranspose); leadEnv = 1; }
                        else leadEnv = 0;
                        bassFreq = Hz(Bass[(step / 4) % Bass.Length] + MusicTranspose);
                    }
                    leadEnv *= 0.99965;
                    leadPhase = (leadPhase + leadFreq / Rate) % 1;
                    bassPhase = (bassPhase + bassFreq / Rate) % 1;
                    s += (leadPhase < 0.25 ? 1 : -1) * 0.055 * leadEnv;   // smal puls = extra gnällig
                    s += (bassPhase < 0.5 ? 1 : -1) * 0.04;
                }

                for (int i = voices.Count - 1; i >= 0; i--)
                {
                    var v = voices[i];
                    double t = (double)v.Pos / v.Len;
                    double f = v.Freq + (v.FreqEnd - v.Freq) * t;
                    v.Phase = (v.Phase + f / Rate) % 1;
                    double w = v.Wave switch
                    {
                        Wave.Square => v.Phase < 0.5 ? 1 : -1,
                        Wave.Saw => v.Phase * 2 - 1,
                        Wave.Triangle => 1 - 4 * Math.Abs(v.Phase - 0.5),
                        _ => rng.NextDouble() * 2 - 1,
                    };
                    s += w * v.Vol * (1 - t);
                    if (++v.Pos >= v.Len) voices.RemoveAt(i);
                }

                if (Muted) s = 0;
                buffer[offset + n] = (float)Math.Clamp(s, -1, 1);
            }
        }
        return count;
    }

    public void Dispose()
    {
        try { output?.Stop(); output?.Dispose(); } catch { }
    }
}
