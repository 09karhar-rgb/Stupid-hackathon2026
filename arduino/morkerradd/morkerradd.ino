/*
  Den mörkerrädda larmklockan

  Den är livrädd för mörker. När någon släcker lampan:
    1. Först gnäller den lite ("hallå...?").
    2. Sedan piper den, och ju längre det är mörkt desto snabbare,
       högre och mer panikartat blir det.
    3. När någon tänder igen spelar den en lättad "tack"-melodi.

  ===== KOPPLING =====

    5V ──── fotoresistor ────┬──── A0
                             │
                          10 kΩ
                             │
    GND ─────────────────────┘

    Pinne 8 ──── summer (+)      summer (−) ──── GND
    Pinne 13 ─── inbyggd lysdiod (lyser när den är rädd, inget att koppla)

  Summern: en PASSIV summer ger bäst ljud (olika toner). En AKTIV summer
  (den med vit lapp/förseglad undersida) fungerar också, men piper alltid
  med samma ton. Sätt då ACTIVE_BUZZER till true.

  ===== ANVÄNDNING =====
  1. Ladda upp sketchen med lampan TÄND. De första 2 sekunderna mäter den
     hur ljust rummet är (lysdioden blinkar under tiden).
  2. Släck lampan och njut.
  3. Fungerar det inte? Öppna Serial Monitor (115200 baud). Där ser du
     ljusvärdet hela tiden och vilka gränser den räknade ut.
*/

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

enum State { CALM, WHIMPER, PANIC };
State state = CALM;

int darkLimit  = 0;
int lightLimit = 0;
unsigned long darkSince = 0;     // när det blev mörkt
unsigned long nextSound = 0;     // när nästa pip ska komma
unsigned long lastPrint = 0;

int readLight() {
  // Medelvärde av några mätningar så att det inte hoppar.
  long sum = 0;
  for (int i = 0; i < 8; i++) sum += analogRead(LDR_PIN);
  return sum / 8;
}

void beep(int freq, int ms) {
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
  beep(1200, 60);
  delay(60);
  beep(1600, 60);
}

void thankYou() {
  // Lättad melodi när ljuset kommer tillbaka.
  const int notes[] = {784, 988, 1175, 1568};
  for (int i = 0; i < 4; i++) {
    beep(notes[i], 90);
    delay(30);
  }
  Serial.println(F("Puh. Tack för att du tände."));
}

void setup() {
  pinMode(BUZZER_PIN, OUTPUT);
  pinMode(LED_PIN, OUTPUT);
  Serial.begin(115200);
  Serial.println(F("Mörkerrädd larmklocka startar. Mäter ljuset..."));
  calibrate();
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
  }

  // --- Byt läge ---
  if (state == CALM && light < darkLimit) {
    state = WHIMPER;
    darkSince = now;
    nextSound = now;
    Serial.println(F("Hallå...? Är det någon där...?"));
  } else if (state != CALM && light > lightLimit) {
    bool wasPanicking = (state == PANIC);
    state = CALM;
    digitalWrite(LED_PIN, LOW);
    noTone(BUZZER_PIN);
    if (wasPanicking) thankYou();
    else Serial.println(F("Åh, det var inget."));
    return;
  } else if (state == WHIMPER && now - darkSince > WHIMPER_MS) {
    state = PANIC;
    Serial.println(F("AAAAAAH! TÄND LAMPAN!"));
  }

  if (state == CALM || now < nextSound) return;

  // --- Låt rädd ---
  if (state == WHIMPER) {
    // Tyst, darrigt gnäll som sjunker i ton.
    digitalWrite(LED_PIN, HIGH);
    for (int f = 700; f > 450; f -= 25) beep(f, 15);
    digitalWrite(LED_PIN, LOW);
    nextSound = now + 900;
  } else {
    // Panik: 0.0 i början, 1.0 när det varit mörkt länge.
    float p = (float)(now - darkSince - WHIMPER_MS) / (FULL_PANIC_MS - WHIMPER_MS);
    if (p > 1.0) p = 1.0;

    int freq  = 1000 + p * 2000;          // högre ton
    int len   = 120 - p * 70;             // kortare pip
    int pause = 600 - p * 540;            // tätare pip
    // Lite slump så att det låter extra nervöst.
    freq += random(-150, 150);

    digitalWrite(LED_PIN, HIGH);
    beep(freq, len);
    digitalWrite(LED_PIN, LOW);
    nextSound = millis() + pause;
  }
}
