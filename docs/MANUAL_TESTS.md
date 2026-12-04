# Manuell och utforskande testning

Testmanus och observationer från utforskande testning av API:et. Varje testfall anger förutsättningar, testdata, steg, förväntat och faktiskt resultat. Avvikelser (`AV-xx`) beskrivs, analyseras och följs upp i [BUGS.md](BUGS.md).

**Status:** ✅ Godkänt · ❌ Fel (avvikelse) · ⚠️ Regel ej beslutad · 🔁 Godkänt vid omtest efter rättning

## Testmiljö

| Del | Värde |
| --- | --- |
| API | Lokalt, `http://localhost:5000` (`dotnet run`, miljö *Development*) |
| Databas | MySQL 8, `simple_auctions`, konto `auctionuser` |
| Verktyg | PowerShell `Invoke-WebRequest` (Postman/.http-fil fungerar likadant) |
| Version | Session 1: commit `205b521` (startkoden). Session 2: med rättning av AV-01 |

> **Obs miljö:** User-secrets läses bara in i *Development*. Startas API:et i en annan miljö måste anslutningssträngen ges via miljövariabeln `ConnectionStrings__AuctionDatabase` (se AV-06).

## Session 1: Grundflöde och felaktig indata (2026-11-29)

**Syfte:** Verifiera att grundflödet fungerar och undersöka hur API:et hanterar felaktiga anrop.
**Teknik:** Ekvivalensklasser (giltig/ogiltig JSON, giltigt/ogiltigt datumformat) och gränsvärden (decimaler, beloppsstorlek).

| ID | Förutsättning | Steg / testdata | Förväntat | Faktiskt (session 1) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-01 | Tom databas | `POST /api/users` `{"email":"test@example.test","password":"DemoPassword123!"}` | 201, id och email utan hash | 201 | ✅ |
| TC-02 | TC-01 | `POST /api/auth/login` med samma uppgifter | 200, sessionscookie sätts | 200 | ✅ |
| TC-03 | Inloggad | `POST /api/auctions` `{"name":"Testauktion","endTime":"2026-12-31T12:00:00Z"}` | 201 | 201 | ✅ |
| TC-04 | TC-03 | `GET /api/auctions` | 200, auktionen listas | 200 | ✅ |
| TC-05 | Inloggad, auktion finns | `POST /api/auctions/1/bids` `{"amount":100}` | 201 | 201 | ✅ |
| TC-06 | TC-05 | `GET /api/auctions/1` | 200, `currentPrice` 100, `ended` false, `winnerId` null | Som förväntat | ✅ |
| TC-07 | Inloggad | `GET /api/users/1` (eget id) | 200 | 200 | ✅ |
| TC-08 | Inloggad | `GET /api/auth/login` | 200, `authenticated: true` | 200 | ✅ |
| TC-09 | Inloggad | `DELETE /api/auth/login` | 204 | 204 | ✅ |
| TC-10 | – | `POST /api/users` med JSON-syntaxfel `{"email":"x@example.test",}` | 400 | 500 | 🔁 AV-01 |
| TC-11 | – | `POST /api/users` med tom body | 400 | 500 | 🔁 AV-01 |
| TC-12 | – | `POST /api/users` med `Content-Type: text/plain` | 415 | 415 | ✅ |
| TC-13 | Inloggad | `POST /api/auctions` `endTime: "2026-12-31 12:00"` | 400 | 500 | 🔁 AV-01 |
| TC-14 | Inloggad | `POST /api/auctions` `endTime: "imorgon"` | 400 | 500 | 🔁 AV-01 |
| TC-15 | Inloggad, auktion finns | Bud `{"amount":100.555}` (3 decimaler) | 400 | 400 | ✅ |
| TC-16 | Inloggad, auktion finns | Bud `{"amount":99999999999999}` (> DECIMAL(12,2)) | 400 | 500 | 🔁 AV-02 |
| TC-17 | Inloggad, auktion finns | Bud `{"amount":"100"}` (sträng) | 201 (R-09, beslut 2026-12-02) | 201 | ✅ AV-03 accepterad |
| TC-18 | Inloggad som säljare | Bud på egen auktion | 403 (R-05, beslut 2026-12-01) | 201 | ❌ AV-04 |
| TC-19 | Högsta bud 100 | Nytt bud `{"amount":100}` | 400 (R-06: minst 100,50, beslut 2026-12-03) | 201 | ❌ AV-05 |

## Session 2: Omtest efter rättning av AV-01 (2026-11-30)

**Syfte:** Verifiera rättningen av AV-01 manuellt, utöver det automatiserade regressionstestet, och pröva närliggande fall.
**Version:** `Program.cs` med `StatusCodeSelector` i `UseExceptionHandler`.

| ID | Förutsättning | Steg / testdata | Förväntat | Faktiskt (session 2) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-10 | – | Som session 1 | 400 | 400 | ✅ |
| TC-11 | – | Som session 1 | 400 | 400 | ✅ |
| TC-13 | Ej inloggad | Som session 1 | 401 | 400 | ❌ AV-07 (400 = AV-01 rättad) |
| TC-14 | Ej inloggad | Som session 1 | 401 | 400 | ❌ AV-07 (400 = AV-01 rättad) |
| TC-20 | Användaren finns inte | `POST /api/auth/login` `{"email":"finnsinte@example.test","password":"x"}` | 401 | 401 | ✅ |
| TC-21 | API startat utan anslutningssträng (miljö *Production*) | `POST /api/auth/login` med giltig body | Appen ska inte starta / tydligt fel | 500 vid anrop; appen startade utan varning | ❌ AV-06 |

## Session 3: Omtest efter rättning av AV-02, gränsvärden för budbelopp (2026-11-30)

**Syfte:** Verifiera rättningen av AV-02 genom hela kedjan endpoint → `BidRules` → databas, och pröva undre gräns.
**Teknik:** Gränsvärdesanalys kring `MaxAmount` (9 999 999 999,99) och kring 0.
**Version:** `BidRules` med `MaxAmount`. Ny testanvändare och auktion skapades för sessionen.

| ID | Förutsättning | Steg / testdata | Förväntat | Faktiskt (session 3) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-16 | Inloggad, auktion finns | Bud `{"amount":99999999999999}` | 400 | 400 | ✅ |
| TC-22 | Inloggad, auktion finns | Bud `{"amount":10000000000.00}` (max + 0,01) | 400 | 400 | ✅ |
| TC-23 | Inloggad, auktion finns | Bud `{"amount":9999999999.99}` (exakt max) | 201, sparas i databasen | 201 | ✅ |
| TC-24 | Inloggad, auktion finns | Bud `{"amount":0}` | 400 (R-04, beslut 2026-12-03) | 201, sparat | 🔁 AV-09 |
| TC-25 | Inloggad, auktion finns | Bud `{"amount":-50}` | 400 (R-04, beslut 2026-12-03) | 201, sparat | 🔁 AV-09 |

**Kommentar:** TC-23 visar att gränsen i `BidRules` och kolumnen `DECIMAL(12,2)` stämmer överens just nu. Bör automatiseras som integrationstest, eftersom gränsen finns på två ställen.

---

## Session 4: Bud efter sluttiden (2026-12-03)

**Syfte:** Verifiera AV-12, som hittades vid kodgranskning men aldrig provats mot API:et.
**Teknik:** Tillståndsövergång (auktion öppen → avslutad). Postman-samlingen med anrop 07 tillfälligt ändrat till sluttid om 30 sekunder.
**Version:** `main` efter PR #8 (registrering med användarnamn).

| ID | Förutsättning | Steg / testdata | Förväntat | Faktiskt (session 4) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-26 | Auktion med sluttid om 30 s; köpare inloggad | Vänta tills sluttiden passerat, bud `{"amount":100}` | 400, budet nekas (R-07) | 201, budet sparat. Omtest: 400 | ✅ AV-12 rättad |
| TC-27 | Samma auktion efter TC-26 | `GET /api/auctions/{id}` | `ended: true`, inget bud efter sluttiden | 200, `ended: true` och budet från TC-26 räknas med. Omtest: budet efter sluttiden räknas inte | ✅ AV-12 rättad |

**Omtest efter rättning (2026-12-03):** Auktion med sluttid om 4 s. Bud före sluttiden → 201; bud efter sluttiden → **400** `"Auction has ended."`; `GET` visar `ended: true` och `currentPrice` 100 (budet efter sluttiden räknas inte). TC-26 och TC-27 ✅.

**Kommentar:** Före rättningen visades auktionen som avslutad men tog ändå emot bud, så vinnare och slutpris kunde ändras i efterhand. Automatiseras som integrationstest i `BidRepositoryTests` (auktion med `end_time` i dåtid i testdatan), eftersom tiden inte går att styra i ett API-test.

---

**Kommentar session 2:** TC-13 och TC-14 kördes utan inloggning i session 2. Att svaret blev 400 (inte 500) bekräftar rättningen av AV-01, men visar också att body valideras före inloggningskontrollen (AV-07). TC-13/TC-14 bör även köras om *inloggad*.

## Kandidater för automatisering

| Testfall | Nivå | Motivering | Status |
| --- | --- | --- | --- |
| TC-10 | API-test | Felet ligger i HTTP-pipelinen och syns bara på API-nivå | ✅ `InvalidRequestTests.Register_WithMalformedJson_Returns400` |
| TC-11, TC-13, TC-14 | API-test (regression AV-01) | Samma orsak som TC-10, andra indata. Lämpligt som `[Theory]` | Ej påbörjat |
| TC-01–TC-09, TC-20 | API-test (Postman/Newman) | Statuskoder, session, inloggning/utloggning | ✅ `postman/SimpleAuctions.postman_collection.json` (16 anrop, 24 kontroller), körs i CI-jobbet `api-postman` (2026-12-02) |
| TC-15, TC-16 via API | API-test (Postman/Newman) | Tre decimaler och över maxbelopp ger 400 genom hela kedjan | ✅ Anrop 13 och 14 i Postman-samlingen |
| TC-16, TC-22, TC-23 | Enhetstest (`BidRules`) | Ren regellogik med gränsvärden, snabbt och isolerat | ✅ `BidRulesTests` (4 fall) |
| TC-26 | Integrationstest | Bud efter sluttiden; tiden går inte att styra i API-test, men en avslutad auktion kan läggas direkt i testdatan | ✅ `BidRepositoryTests.Create_BidAfterEndTime_IsRejected`. Feländring gav rött (2026-12-03) |
| TC-24, TC-25 | Enhetstest (`BidRules`) | Undre gräns för bud (R-04) | ✅ `Validate_AmountBelowMinimum_ReturnsError` (`0.49`, `0`, `-1`) |
| TC-15, TC-18, TC-19, | Enhetstest (`BidRules`) | Regellogik; alla regler beslutade (TC-19: 2026-12-03) | Ej påbörjat |
| TC-23 | Integrationstest | Samspelet mellan `MaxAmount` och databasens kolumngräns | ✅ `BidRepositoryTests` (Testcontainers, MySQL 8.4). Feländring till `DECIMAL(11,2)` gav rött test (2026-12-01) |
| TC-13/TC-14 ej inloggad | API-test | Verifierar ordningen inloggning → validering (AV-07) | Ej påbörjat |

## Vad den manuella testningen tillförde

- **Fel i samverkan, inte i regler:** AV-01 och AV-02 är brister i hur ramverk, validering och databas samverkar. Ett enhetstest av `BidRules` hade inte hittat dem.
- **Saknade krav:** AV-03, AV-04 och AV-05 visar att regler som "minsta höjning" och "bud på egen auktion" måste beslutas innan de kan testas, alltså underlag till kravdokumentet.
- **Oplanerade fynd:** AV-06 hittades av misstag när API:et startades i fel miljö, och AV-07 när ett omtest kördes utan inloggning. Sådant är svårt att förutse i förväg skrivna testfall.
