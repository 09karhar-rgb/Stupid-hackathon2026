# Stupid-hackathon2026
som det låter

## PANIKKNAPPEN

Tryck på den stora knappen ett visst antal gånger (50/100/150) innan tiden (20/30/45 s) tar slut.
Det låter enkelt, men:

- **Snabbfrågor** dyker upp efter ett slumpat antal tryck. Du svarar med svarsknapparna 1–4 innan stapeln är tom.
  Ju längre du kommit, desto kortare svarstid och desto tätare frågor. Ibland byter svaren plats mitt i frågan.
- **Minigames** väntar vid 20 %, 40 %, 60 % och 80 % (🎮 i progressbaren): Lampjakten, Kom ihåg ordningen,
  Vilken är udda?, Stavning, Räkna blinkarna, Mosa stora knappen och Rör ingen knapp.
- **Straff** vid fel svar eller för långsamt svar: du förlorar **sekunder** (3 s, eller 5 s i minigames) eller
  **tryck** (5, eller 10 i minigames).
- **Progressbaren** visar hur långt du kommit. Under en fråga eller ett minigame visar den i stället hur lång tid
  du har kvar att svara. Huvudklockan står still under tiden.
- Stressmoment: hjärtslag när tiden börjar ta slut, panikläge de sista 5 sekunderna, en tempomätare som visar
  om du ligger efter, och en knapp som hånar dig.

### Spela

Öppna `index.html` i en webbläser. Ingen installation behövs.

| Kontroll          | Tangentbord                     | Arduino |
|-------------------|---------------------------------|---------|
| Stora knappen     | Mellanslag / Enter              | pin 2   |
| Svarsknapp 1 (röd)  | `1` / ←                       | pin 3   |
| Svarsknapp 2 (blå)  | `2` / ↑                       | pin 4   |
| Svarsknapp 3 (grön) | `3` / →                       | pin 5   |
| Svarsknapp 4 (gul)  | `4` / ↓                       | pin 6   |

I menyn startar stora knappen spelet, knapp 1 byter mål och knapp 2 byter tid.
På slutskärmen startar stora knappen om och knapp 4 går till menyn.

### Arduino

Sketchen ligger i [`arduino/panikknappen/panikknappen.ino`](arduino/panikknappen/panikknappen.ino).
Koppla varje knapp mellan sin pinne och GND. Inga motstånd behövs, sketchen använder `INPUT_PULLUP`.

**Läge A, USB-serie** (Uno, Nano, Mega m.fl.): ladda upp sketchen som den är. Öppna `index.html` i
**Chrome eller Edge** på en dator, klicka **🔌 Anslut Arduino** och välj kortets port.

**Läge B, tangentbord** (Leonardo, Micro, Pro Micro): avkommentera `#define USE_KEYBOARD` i sketchen.
Kortet beter sig då som ett tangentbord (mellanslag och 1–4) och fungerar i alla webbläsare utan att
du ansluter något.
