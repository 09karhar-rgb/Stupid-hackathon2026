using System.Collections.Concurrent;
using System.IO.Ports;

namespace Panikknappen95;

/// <summary>
/// Lyssnar på ALLA COM-portar samtidigt. Den port som skickar 'P' eller '1'–'4'
/// är Arduinon. Ingen behöver välja port, och den hittar Arduinon igen om man drar ur kabeln.
/// Protokollet kommer från arduino/panikknappen/panikknappen.ino:
///   'P' = mos-knappen, '1'..'4' = svarsknapparna.
/// </summary>
sealed class Arduino : IDisposable
{
    public readonly ConcurrentQueue<int> Buttons = new();   // 0 = mos-knappen, 1..4 = svarsknappar
    readonly ConcurrentDictionary<string, SerialPort> open = new();
    readonly ConcurrentDictionary<string, bool> trying = new();
    readonly System.Threading.Timer rescan;
    volatile string activePort;
    volatile bool disposed;

    public string Status =>
        activePort != null ? $"ARDUINO: {activePort}"
        : open.IsEmpty ? "INGEN ARDUINO. ANVÄND TANGENTBORDET."
        : $"LYSSNAR PÅ {open.Count} PORT(AR). TRYCK PÅ EN KNAPP";

    public bool Connected => activePort != null;

    public Arduino()
    {
        rescan = new System.Threading.Timer(_ => Scan(), null, 0, 3000);
    }

    void Scan()
    {
        if (disposed) return;
        foreach (var kv in open)
        {
            if (!kv.Value.IsOpen) Drop(kv.Key);
        }
        string[] names;
        try { names = SerialPort.GetPortNames(); } catch { return; }
        foreach (var name in names.Distinct())
        {
            if (open.ContainsKey(name) || !trying.TryAdd(name, true)) continue;
            // varje port i en egen tråd, så att en seg Bluetooth-port inte blockerar resten
            Task.Run(() => TryOpen(name));
        }
    }

    void TryOpen(string name)
    {
        try
        {
            var sp = new SerialPort(name, 115200) { DtrEnable = true, ReadTimeout = 50, Encoding = System.Text.Encoding.ASCII };
            sp.DataReceived += (_, _) =>
            {
                try
                {
                    var data = sp.ReadExisting();
                    foreach (var c in data)
                    {
                        int b = c switch { 'P' or 'p' or ' ' => 0, >= '1' and <= '4' => c - '0', _ => -1 };
                        if (b >= 0) { Buttons.Enqueue(b); activePort = name; }
                    }
                }
                catch { }
            };
            sp.ErrorReceived += (_, _) => { };
            sp.Open();
            if (disposed) { sp.Dispose(); return; }
            open[name] = sp;
        }
        catch
        {
            // upptagen (t.ex. Arduino IDE) eller inte en riktig port. Vi försöker igen om 3 s.
        }
        finally
        {
            trying.TryRemove(name, out _);
        }
    }

    void Drop(string name)
    {
        if (open.TryRemove(name, out var sp))
        {
            try { sp.Dispose(); } catch { }
            if (activePort == name) activePort = null;
        }
    }

    public void Dispose()
    {
        disposed = true;
        rescan.Dispose();
        foreach (var name in open.Keys.ToList()) Drop(name);
    }
}
