/*
  ROSTMÄSTAREN 86 – joystick-kontroll

  Ett vanligt joystickmodul (KY-023 / "PS2-joystick", 5 pinnar):
    GND  -> GND
    +5V  -> 5V
    VRx  -> A0
    VRy  -> A1
    SW   -> D2   (knappen när du trycker ner spaken)

  Sketchen skickar ett tecken över USB-serial (115200 baud) när något händer:
    U / D / L / R  = spaken trycktes upp / ner / vänster / höger
    C              = spaken släpptes tillbaka till mitten
    B / b          = knappen trycktes ner / släpptes

  ===== ANVÄNDNING =====
  1. Ladda upp sketchen. RÖR INTE spaken de första sekunderna (mitten mäts upp).
  2. Stäng Serial Monitor i Arduino IDE (annars är porten upptagen).
  3. Öppna rostmastaren.html i Chrome eller Edge och klicka "Anslut Arduino".

  Fel håll? Ändra INVERT_X / INVERT_Y / SWAP_XY nedan.
  Felsökning: avkommentera #define DEBUG_RAW och titta i Serial Monitor.

  Leonardo / Micro / Pro Micro: avkommentera #define USE_KEYBOARD så låtsas
  kortet vara piltangenter + mellanslag och ingen anslutning behövs.
*/

const int  PIN_X  = A0;
const int  PIN_Y  = A1;
const int  PIN_SW = 2;

const bool INVERT_X = false;   // vänster/höger är omvänt -> true
const bool INVERT_Y = false;   // upp/ner är omvänt -> true
const bool SWAP_XY  = false;   // upp/ner och vänster/höger har bytt plats -> true

// Hur långt från mitten (0–512) spaken måste föras för att räknas,
// och hur nära mitten den måste komma tillbaka för att släppas.
const int THRESH_ON  = 260;
const int THRESH_OFF = 160;

const unsigned long DEBOUNCE_MS = 15;

// #define DEBUG_RAW
// #define USE_KEYBOARD

/* ------------------------------------------------------------------ */
#ifdef USE_KEYBOARD
#include <Keyboard.h>
#endif

int  centerX = 512, centerY = 512;
char currentDir = 'C';
bool btnDown = false;
bool btnRaw = false;
unsigned long btnChangedAt = 0;

void calibrate() {
  long sx = 0, sy = 0;
  for (int i = 0; i < 64; i++) {
    sx += analogRead(PIN_X);
    sy += analogRead(PIN_Y);
    delay(4);
  }
  centerX = sx / 64;
  centerY = sy / 64;
}

#ifdef USE_KEYBOARD
uint8_t keyFor(char d) {
  switch (d) {
    case 'U': return KEY_UP_ARROW;
    case 'D': return KEY_DOWN_ARROW;
    case 'L': return KEY_LEFT_ARROW;
    case 'R': return KEY_RIGHT_ARROW;
  }
  return 0;
}
#endif

void sendDir(char d) {
#ifdef USE_KEYBOARD
  if (currentDir != 'C') Keyboard.release(keyFor(currentDir));
  if (d != 'C') Keyboard.press(keyFor(d));
#else
  Serial.write(d);
#endif
  currentDir = d;
}

void setup() {
  Serial.begin(115200);
  pinMode(PIN_SW, INPUT_PULLUP);
  pinMode(LED_BUILTIN, OUTPUT);
  digitalWrite(LED_BUILTIN, HIGH);
  delay(300);
  calibrate();
  digitalWrite(LED_BUILTIN, LOW);
#ifdef USE_KEYBOARD
  Keyboard.begin();
#endif
}

void loop() {
  int dx = analogRead(PIN_X) - centerX;
  int dy = analogRead(PIN_Y) - centerY;
  if (SWAP_XY) { int t = dx; dx = dy; dy = t; }
  if (INVERT_X) dx = -dx;
  if (INVERT_Y) dy = -dy;

  // Starkaste axeln bestämmer riktningen (inga diagonaler).
  int ax = abs(dx), ay = abs(dy);
  int mag = max(ax, ay);
  char dir;
  if (ax >= ay) dir = dx > 0 ? 'R' : 'L';
  else          dir = dy > 0 ? 'D' : 'U';

  if (currentDir == 'C') {
    if (mag > THRESH_ON) sendDir(dir);
  } else {
    if (mag < THRESH_OFF) sendDir('C');
    else if (dir != currentDir && mag > THRESH_ON) sendDir(dir);  // svepte direkt till ett annat håll
  }

  // Knappen (aktiv låg tack vare INPUT_PULLUP)
  bool raw = digitalRead(PIN_SW) == LOW;
  if (raw != btnRaw) { btnRaw = raw; btnChangedAt = millis(); }
  if (raw != btnDown && millis() - btnChangedAt >= DEBOUNCE_MS) {
    btnDown = raw;
#ifdef USE_KEYBOARD
    if (btnDown) Keyboard.press(' '); else Keyboard.release(' ');
#else
    Serial.write(btnDown ? 'B' : 'b');
#endif
    digitalWrite(LED_BUILTIN, btnDown ? HIGH : LOW);
  }

#ifdef DEBUG_RAW
  static unsigned long lastPrint = 0;
  if (millis() - lastPrint > 200) {
    lastPrint = millis();
    Serial.print(F("\nx=")); Serial.print(dx);
    Serial.print(F(" y=")); Serial.print(dy);
    Serial.print(F(" dir=")); Serial.print(currentDir);
    Serial.print(F(" knapp=")); Serial.println(btnDown ? 1 : 0);
  }
#endif

  delay(2);
}
