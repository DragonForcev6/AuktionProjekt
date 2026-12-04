# Bidrag: Sandra

Logg över mitt arbete i projektet, som underlag för individuell rapport och redovisning. Arbetet finns på grenen `av-10-kulturoberoende-meddelande` och i granskningarna av PR #2 och PR #3.

## 2026-11-30: Uppstart

- Accepterade inbjudan till repot, klonade det och startade API:et lokalt (.NET 10).
- *Miljö:* `dotnet run` misslyckades med "address already in use". Felanalys med `lsof -i :5000` visade att en tidigare instans av API:et fortfarande körde. Lärdom: stäng API:et med Ctrl+C, och port 5000 delas på macOS med AirPlay-mottagaren.

## 2026-12-01: Kodgranskning

**PR #2 (AV-02, maxbelopp för bud)**
- Körde enhetstesterna lokalt på PR-grenen: 4 av 4 gröna.
- Hittade **AV-10**: felmeddelandet byggs med stränginterpolering och beror därför på serverns språkinställning (`9999999999,99` på svensk dator).

**PR #3 (CI-pipeline)**
- Hittade **AV-11**: `dotnet-version` låg under `actions/checkout` i stället för i ett eget `actions/setup-dotnet`-steg, så .NET installerades aldrig trots att pipelinen var grön.
- Kontrollerade efter rättningen att steget *setup-dotnet* fanns i körningen och att varningen var borta. Godkände.

## 2026-12-02: AV-10 med TDD

- Skrev testet `Validate_AmountAboveMax_MessageIsCultureInvariant`, som sätter kulturen till `sv-SE`.
- Rött först (1 av 5: meddelandet innehöll `9999999999,99`), committat separat.
- Rättning i `BidRules` med `MaxAmount.ToString(CultureInfo.InvariantCulture)`, sedan grönt (5 av 5).
- Uppdaterade BUGS.md och TODO.md.

## 2026-12-03: Granskningar

**PR #19 (Postman i CI och nya regelbeslut)**
- Under granskning hade regeln för minsta bud ändrats från 1,00 kr till 0,50 kr. Mitt påbörjade test byggde på den gamla regeln och fick ändras innan det kördes.

## 2026-12-03 och 2026-12-04: AV-09 med TDD

- Skrev testet `Validate_AmountBelowMinimum_ReturnsError` med gränsvärdena `0.49`, `0` och `-1`, och ändrade `0.01` till `0.50` i testet för giltiga belopp.
- Rött först (3 av 8 misslyckades), committat separat. Sedan `BidRules.MinAmount = 0.50m` och kontrollen `amount < MinAmount`, grönt (8 av 8).
- Tog bort den oanvända `using System.Runtime.Intrinsics.Arm;` från min tidigare PR (noterad vid granskning av PR #7).
- Hämtade in `main` till min gren innan dokumentationen uppdaterades, för att undvika konflikter med PR #19, som ändrade samma filer.

**Lärdom:** 
- Kontrollera att kraven är aktuella innan testet skrivs. Ett test som bygger på en gammal regel blir rött eller grönt av fel anledning.

## AI-stöd och kontroll

- AI användes för att förstå uppgiften, som stöd vid kodgranskning och för förslag på test och rättning för AV-10.
- Kontroll: förslagen kördes och verifierades själv. Testerna kördes lokalt, testet sågs bli rött av rätt anledning innan koden ändrades, och rättningen av CI kontrollerades i Actions-loggen.