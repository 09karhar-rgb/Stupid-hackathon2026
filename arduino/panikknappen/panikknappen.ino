/*
  Panikknappen – Arduino-kontroll

  ===== STÄLL IN DETTA EFTER DIN KOPPLING =====

  Standardkoppling (analoga pinnar används som vanliga knappingångar):
    A0 -> mos-knappen, A1 -> knapp 1, A2 -> knapp 2, A3 -> knapp 3, A4 -> knapp 4
    Andra anslutningen på varje knapp -> GND

  ANSWER_PINS: pinnarna för dina 4 svarsknappar (alternativ 1, 2, 3, 4).
  PRESS_PIN:   pinnen för en separat stor TRYCK-knapp. Har du bara 4 knappar,
               sätt PRESS_PIN till -1. Då räknas alla 4 knappar som TRYCK när du mosar,
               och väljer alternativ 1–4 när en fråga eller ett minigame visas.

  ANSWER_INVERTED / PRESS_INVERTED:
    Sätt true för en knapp som gör tvärtom (brytande/NC-knapp): den visar 0 i
    knapptestet när den är släppt och 1 när du trycker.

  BUTTONS_TO_GND:
    true  = knappen sitter mellan pinnen och GND (rekommenderas, inga motstånd behövs)
    false = knappen sitter mellan pinnen och 5V med ett pull-down-motstånd (t.ex. 10 kΩ) till GND

  ===== ANVÄNDNING =====
  1. Ladda upp sketchen.
  2. Stäng Serial Monitor i Arduino IDE (annars är porten upptagen).
  3. Öppna index.html i Chrome eller Edge på datorn och klicka "Anslut Arduino".
  4. Tryck på knapparna i menyn: rätt ruta i spelet lyser upp.

  Felsökning: öppna Serial Monitor (115200 baud). Varje knapptryck ska skriva
  P (stora knappen) eller 1, 2, 3, 4.

  Leonardo / Micro / Pro Micro kan i stället låtsas vara ett tangentbord:
  avkommentera #define USE_KEYBOARD så behövs ingen anslutning i webbläsaren.
*/

const int  ANSWER_PINS[4]  = {A1, A2, A3, A4};
const int  PRESS_PIN       = A0;     // -1 om du bara har 4 knappar

// Omvända (brytande) knappar. Här är knapp 4 på A4 omvänd.
const bool ANSWER_INVERTED[4] = {false, false, false, true};
const bool PRESS_INVERTED     = false;
const bool BUTTONS_TO_GND  = true;

// #define USE_KEYBOARD

// Kort debounce så att snabba tryck räknas men studs inte gör det.
const unsigned long DEBOUNCE_MS = 12;

/* ------------------------------------------------------------------ */
#ifdef USE_KEYBOARD
#include <Keyboard.h>
#endif

const uint8_t MAX_BUTTONS = 5;
int  pins[MAX_BUTTONS];
bool inverted[MAX_BUTTONS];
char serialChars[MAX_BUTTONS];
char keys[MAX_BUTTONS];
uint8_t numButtons = 0;

bool stableState[MAX_BUTTONS];
bool lastReading[MAX_BUTTONS];
unsigned long changedAt[MAX_BUTTONS];

void addButton(int pin, char serialChar, char key, bool inv) {
  pins[numButtons] = pin;
  inverted[numButtons] = inv;
  serialChars[numButtons] = serialChar;
  keys[numButtons] = key;
  numButtons++;
}

bool isPressed(uint8_t i) {
  bool level = digitalRead(pins[i]);
  bool pressed = BUTTONS_TO_GND ? (level == LOW) : (level == HIGH);
  return inverted[i] ? !pressed : pressed;
}

void setup() {
  if (PRESS_PIN >= 0) addButton(PRESS_PIN, 'P', ' ', PRESS_INVERTED);
  for (uint8_t i = 0; i < 4; i++) addButton(ANSWER_PINS[i], '1' + i, '1' + i, ANSWER_INVERTED[i]);

  for (uint8_t i = 0; i < numButtons; i++) {
    pinMode(pins[i], BUTTONS_TO_GND ? INPUT_PULLUP : INPUT);
    // starta i det läge knappen faktiskt har, så att inget falskt tryck skickas vid start
    delay(5);
    stableState[i] = isPressed(i);
    lastReading[i] = stableState[i];
    changedAt[i] = 0;
  }
#ifdef USE_KEYBOARD
  Keyboard.begin();
#else
  Serial.begin(115200);
#endif
}

void sendButton(uint8_t i) {
#ifdef USE_KEYBOARD
  Keyboard.write(keys[i]);
#else
  Serial.write(serialChars[i]);
#endif
}

void loop() {
  unsigned long now = millis();
  for (uint8_t i = 0; i < numButtons; i++) {
    bool pressed = isPressed(i);
    if (pressed != lastReading[i]) {
      lastReading[i] = pressed;
      changedAt[i] = now;
    }
    if ((now - changedAt[i]) >= DEBOUNCE_MS && pressed != stableState[i]) {
      stableState[i] = pressed;
      if (pressed) sendButton(i);   // skicka bara när knappen trycks ned
    }
  }
}
