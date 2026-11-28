# Stupid-hackathon2026
som det låter

## PANIKKNAPPEN

Tryck på knapparna ett visst antal gånger (50/100/150) innan tiden (20/30/45 s) tar slut.
Det låter enkelt, men:

- **Snabbfrågor** dyker upp efter ett slumpat antal tryck. Du svarar med svarsknapparna 1–4 innan stapeln är tom.
  Ju längre du kommit, desto kortare svarstid och desto tätare frågor. Ibland byter svaren plats mitt i frågan.
- **Minigames** väntar vid 20 %, 40 %, 60 % och 80 % (🎮 i progressbaren): Lampjakten, Kom ihåg ordningen,
  Vilken är udda?, Stavning, Räkna blinkarna, Mosa och Rör ingen knapp.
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
   - `ANSWER_PINS` är pinnarna för knapp 1–4 (standard är A1, A2, A3, A4).
   - `PRESS_PIN` är pinnen för en separat stor knapp (standard är A0). Sätt den till `-1` om du bara har 4 knappar.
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

## DEN MÖRKERRÄDDA LARMKLOCKAN

En Arduino som är livrädd för mörker. Släcker man lampan gnäller den först lite. Sedan piper den,
och ju längre det är mörkt desto snabbare, högre och mer panikartat blir det. Tänder man igen spelar den
en lättad "tack"-melodi.

### Komponenter

- Arduino Uno (eller Nano)
- Fotoresistor (LDR)
- 10 kΩ-motstånd
- Summer, helst passiv (aktiv fungerar också, men piper bara med en ton)
- Breadboard och kopplingssladdar

### Koppling

| Från | Till |
|---|---|
| 5V | ena benet på fotoresistorn |
| andra benet på fotoresistorn | A0 **och** ena benet på 10 kΩ-motståndet |
| andra benet på motståndet | GND |
| pinne 8 | summer (+) |
| summer (−) | GND |

### Steg för steg

1. Öppna `arduino/morkerradd/morkerradd.ino` i Arduino IDE.
2. Har du en aktiv summer: sätt `ACTIVE_BUZZER = true` högst upp i filen.
3. Ladda upp **med lampan tänd**. De första 2 sekunderna mäter den hur ljust rummet är (lysdioden blinkar).
4. Släck lampan.
5. Reagerar den för lätt eller för sent? Ändra `DARK_FACTOR` (lägre = det måste bli mörkare).
   I Serial Monitor (115200 baud) ser du ljusvärdet hela tiden.

### Välj ljud

Högst upp i sketchen väljer du vad summern spelar vid panik med `SOUND_MODE`:

- `SOUND_BEEPS`: nervösa pip som blir högre och tätare (standard).
- `SOUND_MELODY`: din egen melodi i listan `MELODY`. Den loopar och går fortare ju längre det är mörkt.
  Det finns färdiga exempel att klistra in: sirén, SOS och ett spökligt ljud. Kräver en passiv summer.
- `SOUND_NONE`: summern är tyst och bara datorn låter.

**Riktigt ljud (mp3, ljudklipp eller din egen röst):**

1. Ladda upp sketchen och stäng Serial Monitor.
2. Öppna `morkerradd.html` i **Chrome eller Edge**.
3. Klicka **📁 Välj ljudfil** eller **🎤 Spela in eget**. Testa med **▶ Testa**.
4. Klicka **🔌 Anslut Arduino** och välj porten.
5. Släck lampan. Datorn spelar ditt ljud i loop tills någon tänder. Volymen höjs gradvis om du vill.

Ljudet sparas i webbläsaren till nästa gång.
