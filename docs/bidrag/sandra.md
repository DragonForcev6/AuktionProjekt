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

## 2026-12-04 och 2026-12-07: Granskningar och scrum

**PR #20 och #21 (Veronica, AV-12 och AV-06)**
- PR #20: påpekade att den ändrade samma AV-09-rader som min PR #27. Det visade sig sedan att AV-12 hade lösts på två sätt (400 i `BidRepository` och 409 i endpointen), och gruppen valde Peters lösning med 409 på scrumen.
- PR #21: Förutsåg att PR #20 och #21 skulle krocka i TODO.md och veronica.md. Konflikten uppstod aldrig, eftersom PR #20 inte mergades när gruppen valde Peters lösning för AV-12.

**PR #31 och #32 (Veronica, skärmdumpar och omskriven dokumentation)**
- Hittade att fyra bildtexter inte stämde med bilderna, bland annat att bild 13 inte visade vilket test som föll och att bild 09b visade min PR #27. Rättades i PR #32.

**Scrum (2026-12-04):** Jag tog AV-05.

**Beslut (2026-12-07):** Statuskoden för AV-05 blev 400 (ogiltigt belopp), medan 409 används när auktionens tillstånd stoppar budet.

## 2026-12-08: AV-05 med TDD på två nivåer

**Varv 1, regeln (enhetstester):**
- Två nya tester i `BidRulesTests`: `100.00` och `100.49` ska nekas och `100.50` godkännas när nuvarande pris är 100.
- Lade bara till parametern först, så att testerna kompilerade och kunde bli röda av rätt anledning (2 av 14). Sedan regeln med `MinIncrement = 0.50m` (14 av 14 gröna).
- Döpte parametern till `currentPrice` i stället för `highestBid`, eftersom gruppen diskuterade eget startpris per auktion. Då fungerar regeln även när det inte finns några bud.

**Varv 2, databasen (integrationstester):**
- Regeln fungerade, men `BidRepository` skickade aldrig det högsta budet till den, så i API:et godkändes fortfarande två bud på 100.
- Två integrationstester mot riktig MySQL i Docker (Testcontainers). Rött (1 av 3: `Actual: null`).
- `BidRepository.Create` hämtar nu högsta budet med `SELECT MAX(amount)` och skickar det till regeln (3 av 3 gröna; enhets- och API-testerna fortfarande gröna).

**Avsiktlig feländring:** Ändrade `<` till `<=` i regeln. Gränstestet för `100.50` blev rött, vilket visar att det skyddar regeln. Återställt utan commit.

**Kvarvarande risk:** samtidiga bud kan båda läsa samma högsta bud och båda godkännas. Dokumenterat i BUGS.md och ska med i testplanen.

## 2026-12-14–16: Startpris och beskrivning (R-04) med TDD i tre varv

**Varv 1, reglerna (enhetstester):** `AuctionRules.ValidateStartPrice` nekar minus, fler än två decimaler och belopp över maxbeloppet. Testerna var röda först (3 av 41), sedan grönt.

**Varv 2, databasen (integrationstester):** Nya `AuctionRepositoryTests`. Startpris och beskrivning sparades inte (`Expected 100.50, Actual 0`). Efter ändringen i `AuctionRepository` gröna.

**Varv 3, första budet:** Med startpris 100 godkändes ett första bud på 100.49 (`Actual: null`). `BidRepository` hämtar nu startpriset och jämför med det om det inte finns några bud (`highestBid ?? startPrice`).

**Endpointen:** `startPrice` och `description` kan skickas med när man skapar en auktion. Testad manuellt i Postman (TC-30–TC-36, session 6 i MANUAL_TESTS), eftersom endpointen kräver inloggning och API-testerna inte har någon databas.

**Merge med Peters PR #51:** Vi hade ändrat `AuctionRepository.cs` båda två, och båda hade skapat `AuctionRepositoryTests.cs`. I den sammanslagna versionen behövde Peters `GetAll` också läsa `start_price` och `description`, annars hade listningen gett 500. Peters integrationstester för `GetAll` hade fångat det.

**Lärt mig:** Postman för manuella tester (egen samling, environment, session via cookie). Felsökning när API:et svarade 500: orsaken står i API:ets terminal och inte i Postman.

## 2026-12-14–16: Granskningar

- **#44 (Gitleaks):** Föreslog att kontrollera nedladdningen mot en kontrollsumma. Genomfört i #47.
- **#47:** Föreslog att kontrollsumman skulle stå direkt i `ci.yml` i stället för att hämtas från samma release. Genomfört.
- **#45 (Postman 18/19) och #46 (Render-deploy):** Föreslog att deploy-jobbet skulle bli rött i stället för att hoppas över när deploy-hooken saknas. Genomfört.


## AI-stöd och kontroll

- AI användes för att förstå uppgiften, som stöd vid kodgranskning och för förslag på test och rättning för AV-10.
- Kontroll: förslagen kördes och verifierades själv. Testerna kördes lokalt, testet sågs bli rött av rätt anledning innan koden ändrades, och rättningen av CI kontrollerades i Actions-loggen.