# PANIKKNAPPEN 95

Tryck 100 gånger på 30 sekunder. Det låter lätt. Det är det inte.

Ett medvetet dumt, irriterande och stressigt retrospel i C# (Windows), byggt för stupid-hackathon.
320x200 pixlar, EGA-färger, handritat typsnitt och en chiptune-slinga som går fortare och ljusare ju mindre tid som är kvar.

## Det dumma

- **Startskärmen** ber dig trycka på 3. Ibland räcker inte det.
- **Användarvillkor** varje gång. Mosa för att scrolla. Svarsalternativen är JA och JA.
- **Nedräkning**: 3, 2, 1, 0,5, 0,25, 0,125, KÖR.
- **Räknaren och klockan byter format**: romerska siffror, binärt, hex, "TYP 47", millisekunder, bildrutor eller bara "TILLRÄCKLIGT".
- **Händelser mitt i allt**:
  - lagg som äter dina tryck
  - en gem-assistent som vill hjälpa
  - blåskärm som kräver knapp 3
  - kak-popup med fyra GODKÄNN
  - reklam som inte går att hoppa över
  - kosmisk strålning som tar tryck
  - baklängesläge där mos-knappen drar av
  - hån
- **Räknaren går på lunch**: räknaren och stapeln försvinner i några tryck. Räkna själv, för sedan frågar spelet vilket tryck du är på.
- **Memorera mitt i mosandet**: en sekvens visas kort medan du fortsätter trycka. Några tryck senare ska du knappa in den.
- **Minigames** var 11–16:e tryck. Fel ger −10 tryck. Rätt ger ingenting.
  - CAPTCHA
  - mattesprov
  - kom ihåg (en siffra längre varje gång, ibland baklänges)
  - vilket tryck är du på?
  - reaktionstest med falskt grönt
  - rör ingenting
  - mosa
  - språkkurs
  - obligatorisk uppdatering
  - logik
- **Vid 100 tryck** måste du bekräfta två gånger med rätt knapp innan tiden går ut. Annars hamnar du på 90.

## Kontroller

| Knapp | Arduino | Tangentbord |
|---|---|---|
| Mos-knappen | A0 (`P`) | Mellanslag, Enter, musklick |
| Svarsknapp 1–4 | A1–A4 (`1`–`4`) | 1–4 eller piltangenterna |

Övriga tangenter:
- **M** stänger av ljudet.
- **F11** växlar fullskärm.
- **Esc** ger upp.

Arduinon ska köra samma sketch som tidigare: `arduino/panikknappen/panikknappen.ino`.
Spelet lyssnar på alla COM-portar samtidigt och hittar Arduinon själv. Du behöver inte välja port.

**Viktigt:** när spelet är igång håller det COM-porten. Stäng spelet innan du laddar upp kod från Arduino IDE.

## Köra spelet

Du behöver Windows och **.NET 8 SDK**: https://dotnet.microsoft.com/download/dotnet/8.0

Öppna en terminal i den här mappen (`csharp/Panikknappen95`) och kör:

```
dotnet run
```

Första gången hämtas paketen NAudio (ljud) och System.IO.Ports (Arduino) automatiskt.
Du kan också öppna `Panikknappen95.csproj` i Visual Studio och trycka F5.

För att göra en .exe som går att dela:

```
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

Filen hamnar i `bin/Release/net8.0-windows/win-x64/publish/Panikknappen95.exe`.
