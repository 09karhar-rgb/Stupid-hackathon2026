/*
  Den mörkerrädda larmklockan

  Den är livrädd för mörker. När någon släcker lampan:
    1. Först gnäller den lite ("hallå...?").
    2. Sedan får den panik och spelar sitt larmljud, som blir
       snabbare ju längre det är mörkt.
    3. När någon tänder igen spelar den en lättad "tack"-melodi.

  ===== VÄLJ LJUD =====

  SOUND_MODE bestämmer vad summern spelar vid panik:
    SOUND_BEEPS  = nervösa pip som blir högre och tätare (standard)
    SOUND_MELODY = din egen melodi, se MELODY längre ner. Den loopar
                   och går fortare och fortare ju längre det är mörkt.
    SOUND_NONE   = summern är tyst. Använd det om du bara vill att
                   datorn ska spela ljudet (morkerradd.html).

  Vill du ha ett RIKTIGT ljud (mp3, ljudklipp, din egen röst)?
  Öppna morkerradd.html i Chrome eller Edge, välj en ljudfil och klicka
  "Anslut Arduino". Då spelar datorn ljudet när Arduinon får panik.

  ===== KOPPLING =====

    5V ──── fotoresistor ────┬──── A0
                             │
                          10 kΩ
                             │
    GND ─────────────────────┘

    Pinne 8 ──── summer (+)      summer (−) ──── GND
    Pinne 13 ─── inbyggd lysdiod (lyser när den är rädd, inget att koppla)

  Summern: en PASSIV summer ger bäst ljud (olika toner, krävs för
  melodier). En AKTIV summer piper alltid med samma ton. Sätt då
  ACTIVE_BUZZER till true.

  ===== ANVÄNDNING =====
  1. Ladda upp sketchen med lampan TÄND. De första 2 sekunderna mäter den
     hur ljust rummet är (lysdioden blinkar under tiden).
  2. Släck lampan och njut.
  3. Fungerar det inte? Öppna Serial Monitor (115200 baud). Där ser du
     ljusvärdet hela tiden och vilka gränser den räknade ut.
*/

/* ===== NOTER (frekvens i Hz) ===== */
#define PAUS 0
#define NOTE_C4 262
#define NOTE_D4 294
#define NOTE_E4 330
#define NOTE_F4 349
#define NOTE_G4 392
#define NOTE_A4 440
#define NOTE_B4 494
#define NOTE_C5 523
#define NOTE_D5 587
#define NOTE_E5 659
#define NOTE_F5 698
#define NOTE_G5 784
#define NOTE_A5 880
#define NOTE_B5 988
#define NOTE_C6 1047

enum SoundMode { SOUND_BEEPS, SOUND_MELODY, SOUND_NONE };

/* ===== STÄLL IN DETTA ===== */

const SoundMode SOUND_MODE = SOUND_BEEPS;

// Din egen melodi: { not, längd i ms }. Använd PAUS för tystnad.
// Standard: "Blinka lilla stjärna där", passande nog.
const int MELODY[][2] = {
  {NOTE_C5, 300}, {NOTE_C5, 300}, {NOTE_G5, 300}, {NOTE_G5, 300},
  {NOTE_A5, 300}, {NOTE_A5, 300}, {NOTE_G5, 600},
  {NOTE_F5, 300}, {NOTE_F5, 300}, {NOTE_E5, 300}, {NOTE_E5, 300},
  {NOTE_D5, 300}, {NOTE_D5, 300}, {NOTE_C5, 600},
  {PAUS, 400},
};
// Fler att testa: byt ut raderna ovan mot någon av dessa.
//
// Sirén:
//   {NOTE_A5, 400}, {NOTE_E5, 400},
//
// "Hjälp!" (tre korta, tre långa, tre korta = SOS):
//   {NOTE_A5, 120}, {PAUS, 80}, {NOTE_A5, 120}, {PAUS, 80}, {NOTE_A5, 120}, {PAUS, 200},
//   {NOTE_A5, 360}, {PAUS, 80}, {NOTE_A5, 360}, {PAUS, 80}, {NOTE_A5, 360}, {PAUS, 200},
//   {NOTE_A5, 120}, {PAUS, 80}, {NOTE_A5, 120}, {PAUS, 80}, {NOTE_A5, 120}, {PAUS, 600},
//
// Spökligt:
//   {NOTE_E4, 500}, {NOTE_G4, 500}, {NOTE_B4, 500}, {NOTE_A4, 800}, {PAUS, 300},

const int  LDR_PIN       = A0;
const int  BUZZER_PIN    = 8;
const int  LED_PIN       = LED_BUILTIN;
const bool ACTIVE_BUZZER = false;   // true om du har en aktiv summer

// Hur mörkt det ska vara, jämfört med ljusnivån vid start.
// 0.5 = mörkt när ljuset har sjunkit till hälften.
const float DARK_FACTOR  = 0.5;
// Det måste bli ljusare än så här för att den ska lugna sig igen.
// Glappet mellan gränserna gör att den inte fladdrar fram och tillbaka.
const float LIGHT_FACTOR = 0.7;

// Hur länge den gnäller innan den får panik (ms).
const unsigned long WHIMPER_MS = 2500;
// Efter så här lång tid i mörker är paniken på max (ms).
const unsigned long FULL_PANIC_MS = 20000;

/* ------------------------------------------------------------------ */

const int MELODY_LEN = sizeof(MELODY) / sizeof(MELODY[0]);

enum State { CALM, WHIMPER, PANIC };
State state = CALM;

int darkLimit  = 0;
int lightLimit = 0;
unsigned long darkSince = 0;     // när det blev mörkt
unsigned long nextSound = 0;     // när nästa ljud ska komma
unsigned long lastPrint = 0;
int melodyPos = 0;

int readLight() {
  // Medelvärde av några mätningar så att det inte hoppar.
  long sum = 0;
  for (int i = 0; i < 8; i++) sum += analogRead(LDR_PIN);
  return sum / 8;
}

// Spelar en ton och väntar tills den är klar.
void beep(int freq, int ms) {
  if (freq == PAUS) { delay(ms); return; }
  if (ACTIVE_BUZZER) {
    digitalWrite(BUZZER_PIN, HIGH);
    delay(ms);
    digitalWrite(BUZZER_PIN, LOW);
  } else {
    tone(BUZZER_PIN, freq, ms);
    delay(ms);
    noTone(BUZZER_PIN);
  }
}

// Rader som börjar med # läses av morkerradd.html.
void sendState() {
  Serial.println(state == PANIC ? F("#PANIK") : state == WHIMPER ? F("#GNALL") : F("#LUGN"));
}

void calibrate() {
  long sum = 0;
  int n = 0;
  unsigned long start = millis();
  while (millis() - start < 2000) {
    sum += readLight();
    n++;
    digitalWrite(LED_PIN, (millis() / 150) % 2);
    delay(20);
  }
  digitalWrite(LED_PIN, LOW);
  int bright = sum / n;
  darkLimit  = bright * DARK_FACTOR;
  lightLimit = bright * LIGHT_FACTOR;

  Serial.print(F("Ljusnivå vid start: "));
  Serial.print(bright);
  Serial.print(F("  mörkt under: "));
  Serial.print(darkLimit);
  Serial.print(F("  ljust igen över: "));
  Serial.println(lightLimit);

  if (bright < 100) {
    Serial.println(F("Varning: väldigt mörkt redan vid start. Var lampan tänd? Kolla kopplingen."));
  }

  // Liten "jag är redo"-signal.
  if (SOUND_MODE != SOUND_NONE) {
    beep(1200, 60);
    delay(60);
    beep(1600, 60);
  }
}

void thankYou() {
  Serial.println(F("Puh. Tack för att du tände."));
  if (SOUND_MODE == SOUND_NONE) return;
  // Lättad melodi när ljuset kommer tillbaka.
  const int notes[] = {784, 988, 1175, 1568};
  for (int i = 0; i < 4; i++) {
    beep(notes[i], 90);
    delay(30);
  }
}

void setup() {
  pinMode(BUZZER_PIN, OUTPUT);
  pinMode(LED_PIN, OUTPUT);
  Serial.begin(115200);
  Serial.println(F("Mörkerrädd larmklocka startar. Mäter ljuset..."));
  calibrate();
  sendState();
}

void loop() {
  int light = readLight();
  unsigned long now = millis();

  if (now - lastPrint > 500) {
    lastPrint = now;
    Serial.print(F("ljus: "));
    Serial.print(light);
    Serial.print(F("  läge: "));
    Serial.println(state == CALM ? F("lugn") : state == WHIMPER ? F("gnäller") : F("PANIK"));
    sendState();   // så att webbsidan hänger med även om den ansluts sent
  }

  // --- Byt läge ---
  if (state == CALM && light < darkLimit) {
    state = WHIMPER;
    darkSince = now;
    nextSound = now;
    Serial.println(F("Hallå...? Är det någon där...?"));
    sendState();
  } else if (state != CALM && light > lightLimit) {
    bool wasPanicking = (state == PANIC);
    state = CALM;
    digitalWrite(LED_PIN, LOW);
    noTone(BUZZER_PIN);
    sendState();
    if (wasPanicking) thankYou();
    else Serial.println(F("Åh, det var inget."));
    return;
  } else if (state == WHIMPER && now - darkSince > WHIMPER_MS) {
    state = PANIC;
    melodyPos = 0;
    nextSound = now;
    Serial.println(F("AAAAAAH! TÄND LAMPAN!"));
    sendState();
  }

  if (state == CALM) return;

  // Lysdioden blinkar av rädsla, även när summern är tyst.
  digitalWrite(LED_PIN, (now / (state == PANIC ? 100 : 400)) % 2);

  if (SOUND_MODE == SOUND_NONE || now < nextSound) return;

  // --- Låt rädd ---
  if (state == WHIMPER) {
    // Tyst, darrigt gnäll som sjunker i ton.
    for (int f = 700; f > 450; f -= 25) beep(f, 15);
    nextSound = millis() + 900;
    return;
  }

  // Panik: 0.0 i början, 1.0 när det varit mörkt länge.
  float p = (float)(now - darkSince - WHIMPER_MS) / (FULL_PANIC_MS - WHIMPER_MS);
  if (p > 1.0) p = 1.0;

  if (SOUND_MODE == SOUND_MELODY) {
    // En not i taget, så att den hinner märka om lampan tänds.
    // Tempot ökar upp till dubbelt så fort.
    float speed = 1.0 - 0.5 * p;
    int freq = MELODY[melodyPos][0];
    int len  = MELODY[melodyPos][1] * speed;
    beep(freq, len * 0.9);
    nextSound = millis() + len * 0.1;
    melodyPos = (melodyPos + 1) % MELODY_LEN;
  } else {
    int freq  = 1000 + p * 2000;          // högre ton
    int len   = 120 - p * 70;             // kortare pip
    int pause = 600 - p * 540;            // tätare pip
    freq += random(-150, 150);            // lite slump, extra nervöst
    beep(freq, len);
    nextSound = millis() + pause;
  }
}
