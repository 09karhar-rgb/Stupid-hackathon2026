/*
  Panikknappen – Arduino-kontroll

  Koppling (alla knappar mellan pinnen och GND, inga motstånd behövs – INPUT_PULLUP):
    Pin 2  -> stora röda TRYCK-knappen
    Pin 3  -> svarsknapp 1 (röd)
    Pin 4  -> svarsknapp 2 (blå)
    Pin 5  -> svarsknapp 3 (grön)
    Pin 6  -> svarsknapp 4 (gul)

  Läge A – USB-serie (Uno, Nano, Mega, Leonardo …):
    Kortet skickar 'P' för stora knappen och '1'..'4' för svarsknapparna, 115200 baud.
    Öppna index.html i Chrome/Edge och klicka "Anslut Arduino".

  Läge B – tangentbord (endast Leonardo, Micro, Pro Micro och andra med inbyggd USB):
    Avkommentera raden  #define USE_KEYBOARD  nedan.
    Kortet skriver då mellanslag och 1–4 som ett vanligt tangentbord, så spelet
    fungerar i alla webbläsare utan att ansluta något.
*/

// #define USE_KEYBOARD

#ifdef USE_KEYBOARD
#include <Keyboard.h>
#endif

const uint8_t NUM_BUTTONS = 5;
const uint8_t PINS[NUM_BUTTONS]        = {2, 3, 4, 5, 6};
const char    SERIAL_CHARS[NUM_BUTTONS] = {'P', '1', '2', '3', '4'};
const char    KEYS[NUM_BUTTONS]         = {' ', '1', '2', '3', '4'};

// Kort debounce så att snabba tryck på stora knappen räknas, men studs inte gör det.
const unsigned long DEBOUNCE_MS = 12;

bool stableState[NUM_BUTTONS];
bool lastReading[NUM_BUTTONS];
unsigned long changedAt[NUM_BUTTONS];

void setup() {
  for (uint8_t i = 0; i < NUM_BUTTONS; i++) {
    pinMode(PINS[i], INPUT_PULLUP);
    stableState[i] = HIGH;
    lastReading[i] = HIGH;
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
  Keyboard.write(KEYS[i]);
#else
  Serial.write(SERIAL_CHARS[i]);
#endif
}

void loop() {
  unsigned long now = millis();
  for (uint8_t i = 0; i < NUM_BUTTONS; i++) {
    bool reading = digitalRead(PINS[i]);
    if (reading != lastReading[i]) {
      lastReading[i] = reading;
      changedAt[i] = now;
    }
    if ((now - changedAt[i]) >= DEBOUNCE_MS && reading != stableState[i]) {
      stableState[i] = reading;
      if (reading == LOW) sendButton(i);   // LOW = nedtryckt (pull-up)
    }
  }
}
