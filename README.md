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

### Spela med Arduino-knappar

Spelet styrs med **4 fysiska knappar** kopplade till en Arduino. En extra stor TRYCK-knapp går också att koppla in.

- **När du mosar:** alla knappar räknas som TRYCK.
- **När en fråga eller ett minigame visas:** knapp 1–4 väljer alternativ 1–4. Varje alternativ har samma färg som sin knapp (1 röd, 2 blå, 3 grön, 4 gul).
- **I menyn:** knapp 1 byter mål, knapp 2 byter tid, knapp 3 eller 4 startar.
- **På slutskärmen:** knapp 1–3 spelar igen, knapp 4 går till menyn.

#### Steg för steg

1. Öppna `arduino/panikknappen/panikknappen.ino` i Arduino IDE.
2. Ställ in dina pinnar högst upp i filen:
   - `ANSWER_PINS` är pinnarna för knapp 1–4 (standard är 3, 4, 5, 6).
   - `PRESS_PIN` är pinnen för en separat stor knapp (standard är 2). Sätt den till `-1` om du bara har 4 knappar.
   - `BUTTONS_TO_GND = true` om knapparna sitter mellan pinne och GND (inga motstånd behövs). Sätt `false` om de sitter mot 5V med pull-down-motstånd.
3. Ladda upp sketchen. Kontrollera gärna i Serial Monitor (115200 baud) att varje knapp skriver `1`, `2`, `3`, `4` (eller `P`).
4. **Stäng Serial Monitor**, annars är porten upptagen.
5. Öppna `index.html` i **Chrome eller Edge** på datorn och klicka **🔌 Anslut Arduino**. Välj Arduinons port.
6. Tryck på knapparna i menyn. Rutan för den knapp du trycker på lyser upp, så ser du att kopplingen stämmer.
   Nästa gång ansluter spelet automatiskt.

Har du en Leonardo, Micro eller Pro Micro kan du i stället avkommentera `#define USE_KEYBOARD`. Då beter sig
kortet som ett tangentbord och du behöver inte klicka Anslut.

Utan Arduino kan du testa med tangenterna `1`–`4` (eller piltangenterna) och mellanslag.

Kopplingsschema och dellista: [`docs/koppling.html`](docs/koppling.html)
