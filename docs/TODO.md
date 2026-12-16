# Att göra

Här samlar vi det som är kvar att göra och det som väntar på beslut. Bocka av när något är klart. Fel och avvikelser följs upp i [BUGS.md](BUGS.md).

**AV-xx betyder Avvikelse nummer xx**, alltså ett fel eller något som inte beter sig som det ska. Samma nummer används överallt: i BUGS.md, MANUAL_TESTS.md, testkoden och commit-meddelandena.

## Bestämt, ska byggas (med TDD)

- [x] **Visa vinnaren för en avslutad auktion:** svaret visar högsta budgivarens id och användarnamn. `AuctionWinnerEndpointTests` (3/3 godkända, 2026-12-15).
- [x] **Buda på en auktion som inte finns ger 404:** `AdminAuthorizationTests.PlaceBid_WhenAuctionDoesNotExist_Returns404` (1/1 godkänt, 2026-12-15).
- [x] **AV-04, säljaren får inte buda på sin egen auktion** (beslut 2026-12-01, R-05). Peter.
  - Kodändringen, manuellt Postman-omtest (403) och API-regressionstestet är klara; testet finns i `AdminAuthorizationTests`.
  - AV-05 är klar: `BidRepository.Create` läser nu högsta budet innan budet sparas. Kontrollen av säljaren kan läggas på samma ställe eller i endpointen.

### Nya funktioner (beslut 2026-12-07, se [REQUIREMENTS.md](REQUIREMENTS.md))

- [ ] **Databasändringarna först, i en gemensam PR:** beskrivning, startpris, starttid, kategori (egen tabell) i `Database/Database.sql`. Kategorierna finns än så länge bara i Peters lokala databas (DBeaver) och måste in i skriptet, annars har varken vi andra eller CI dem.
- [x] **Inloggning med användarnamn eller e-post** (R-23), med spärren per konto (R-25). Veronica, 2026-12-15.
- [ ] **Eget startpris** (R-04, R-06). Regeln är förberedd: `BidRules.Validate` tar emot `currentPrice`, så när startpriset finns i databasen behöver `BidRepository.Create` bara skicka högsta budet, eller startpriset om det inte finns några bud (AV-05).
- [ ] **Valfri starttid.** Inga bud före starttiden (R-30).
- [ ] **Kategori på auktioner** (R-31). Peter.
- [x] **Lista aktiva auktioner**, med filter för avslutade och sortering på namn, nuvarande bud, antal bud och säljare (R-32, R-33).
- [ ] **Mina auktioner** (även de som inte har startat) och **auktioner jag har budat på** (R-34).
- [x] **Admin kan ta bort en auktion när som helst**, och buden tas bort samtidigt. Utan session 401, vanlig användare 403, admin 204 och efterföljande GET 404 (R-22; Postman, session 5 i `MANUAL_TESTS.md`).
- [ ] **401 och 403 testade** på alla skyddade endpoints.
  - [x] `GET /api/users/{id}` utan inloggning → 401 (`UserProfileTests`, 2026-12-08).
  - [ ] `GET /api/users/{id}` för någon annans profil → 403 (kräver inloggning, alltså databas eller Postman).

## Väntar på beslut, eller beslutat med något kvar

- [x] **Belopp som text (AV-03):** Beslut 2026-12-02: både `100` och `"100"` godkänns (R-09). Ingen kodändring.
  - [x] Låst med Postman-anrop 16 (`"150"` → 201) och 17 (`"200.555"` → 400) (2026-12-07).
- [x] **Minsta höjning och första bud:** Beslut 2026-12-03: startpris 0, varje bud minst 0,50 kr högre. Båda delarna är klara (AV-09 och AV-05). Ett för lågt bud ger 400 (beslut 2026-12-07).
- [x] **Auktionstyp:** Engelsk auktion med stigande bud (beslut 2026-12-01). Ingen "köp nu" och ingen förlängning i sista sekunden.
- [x] **Kravdokument:** [REQUIREMENTS.md](REQUIREMENTS.md) med auktionstyp, regler, gränsfall och beslutslogg.
- [x] **Produkter:** Beslut 2026-12-03: köksredskap, påhittade.
  - [ ] Använd köksredskap som auktionsnamn i testdata och Postman, t.ex. "Gjutjärnsgryta 4 l" i stället för "Gammal synt".
- [x] **AV-12, statuskod för bud efter sluttiden:** Beslut 2026-12-04: 409 Conflict, Peters lösning.
- [x] **Molntjänst:** Beslut 2026-12-10: **Render** (läraren), i stället för Azure som vi valde 2026-12-07. Azure-kontot gick inte att skapa. Se beslutsloggen i [REQUIREMENTS.md](REQUIREMENTS.md).
  - [x] MySQL-databasen ligger på Aiven (MySQL 8.4, Frankfurt), eftersom Render inte har MySQL. Veronica satte upp Render och Aiven (2026-12-10).
- [x] **Funktioner och regler:** Beslut 2026-12-07 om inloggning, startpris, kategori, starttid, sortering, filter och admin. Se "Nya funktioner" ovan.
  - [ ] Kvar att bestämma: hur man blir admin, statuskod för bud före starttiden, standardsortering.
- [x] **Gemensamt repo:** https://github.com/DragonForcev6/AuktionProjekt (2026-11-30). Alla är inbjudna.
- [x] **Regler för `main`:** Ingen pushar direkt till `main`, allt går via pull request. Det krävs minst ett godkännande från någon annan, och nya ändringar efter ett godkännande kräver ett nytt. Pipelinen måste vara grön.

## Kan göras utan att vänta på någon

- [ ] **Testplan** (`docs/TESTPLAN.md`): Vad vi testar, vilka risker som är viktigast, vilka testmetoder vi använder och varför, testdata och miljö. Den ska med i inlämningen och saknas helt än.
- [x] **Säkerhetsfynd:** [AV-14](BUGS.md#av-14): inloggningen har ingen spärr mot att gissa lösenord. Visat med TC-26 (30 felaktiga inloggningar, alla 401, inget 429). Åtgärd: krav på lösenordet och spärr i 5 minuter efter 5 felaktiga försök (2026-12-07, Veronica).
  - [x] **Lösenordskrav:** minst 12 tecken, stor och liten bokstav och siffra, annars 400. `UserRegistrationRulesTests` (2026-12-07).
  - [x] **Spärr:** 429 i 5 minuter efter 5 felaktiga inloggningar, per konto. `LoginAttemptTrackerTests` och `LoginBlockTests` (2026-12-07).
  - [ ] Spärr per IP-adress (förslag, inte bestämt): kräver `ForwardedHeaders` på Azure och en högre gräns. Se kända begränsningar i AV-14.
- [ ] **Driftsättning:** Till Azure, se [PIPELINE.md](PIPELINE.md). Den ska bara ske när tester, CodeQL och dependency gate är godkända, och lösenorden ska ligga i GitHub Secrets.
- [ ] **Postman efter driftsättning:** Kör samma samling mot molnadressen för att se att allt fungerar där (`--env-var baseUrl=...`).
- [x] **Postman, AV-04:** Säljaren försökte buda på sin egen auktion → 403 (2026-12-13; `MANUAL_TESTS.md`, session 5).
  - [ ] Spärr per IP-adress (förslag, inte bestämt): kräver `ForwardedHeaders` i molnet och en högre gräns. Se kända begränsningar i AV-14.
- [ ] **Driftsättning:** Till Render, se [PIPELINE.md](PIPELINE.md). Deploy-jobbet är klart (2026-12-10) och körs bara efter merge när testerna är gröna. Render och Aiven är uppsatta och API:et är live på https://auktioner-api.onrender.com (2026-12-10). Kvar: deploy hooken i GitHub Secrets.
- [x] **Postman efter driftsättning:** Samlingen körd mot Render: 34 av 34 kontroller gröna (2026-12-10). Görs för hand i Postman med en egen environment, inte i CI.
- [x] **Postman när AV-04 är klar:** Ett anrop där säljaren budar på sin egen auktion → 403.
- [x] **Postman, läsa utan att vara inloggad:** Visa att `GET /api/auctions` och `GET /api/auctions/{id}/bids` ger 200 utan inloggning. Klart med anrop 10b och 10c (2026-12-07).
- [x] **Postman, minsta höjning (AV-05):** Anrop 18 (150,49 → 400 med exakt felmeddelande) och 19 (150,50 → 201), efter anrop 16 som lägger budet 150 (2026-12-10).
- [x] **Gitleaks:** Letar efter lösenord och nycklar i hela git-historiken (jobbet `secret-scan` i `ci.yml`, 2026-12-10). Kvar: lägg till det som krav i rulesetet efter merge, och en demo-PR som visar att det blir rött.

## Klart

- [x] **AV-01, trasig JSON gav 500:** Rättad med API-test (2026-11-30).
- [x] **AV-02, för stort bud gav 500:** Enhetstester i `BidRulesTests` och en övre gräns i `BidRules` (2026-11-30).
- [x] **CI-pipeline, första versionen:** Bygge, enhetstester, API-tester och testresultat som artefakt (2026-11-30).
- [x] **Integrationstest för TC-23:** `BidRepositoryTests` sparar ett bud på maxbeloppet i en riktig MySQL. Med fel kolumnstorlek (`DECIMAL(11,2)`) blev det rött (2026-12-01).
- [x] **Integrationstester i CI:** Eget steg i `ci.yml` (2026-12-02).
- [x] **Postman-samling:** 16 anrop och 24 kontroller, körs i CI med Newman (2026-12-02). Utökad till 20 anrop och 30 kontroller (2026-12-07) och till 22 anrop och 34 kontroller (2026-12-10).
- [x] **GitHub-issues:** Alla öppna avvikelser upplagda som issues #10–#17 (2026-12-02).
- [x] **AV-10, felmeddelandet berodde på datorns språk:** Enhetstest med svensk inställning (rött), rättat med `InvariantCulture` (grönt) (2026-12-02).
- [x] **Grön pipeline krävs för merge:** Båda CI-jobben måste vara gröna (2026-12-03).
- [x] **Dependency gate:** Stoppar vid sårbara NuGet-paket av nivå High eller Critical. Testad med ett sårbart paket (2026-12-03).
- [x] **AV-06, appen startade utan anslutningssträng:** API-test (rött), kontroll i `Program.cs` (grönt), feländring och omtest (2026-12-03, issue #13).
- [x] **AV-07, 401 före 400:** API-test med tre fall, inloggningskontroll i `Program.cs` innan bodyn läses (2026-12-03, issue #14).
- [x] **AV-09, bud under 0,50 kr nekas:** Enhetstester med `0.49`, `0` och `-1` (rött), `BidRules.MinAmount` (grönt) (2026-12-03, issue #15).
- [x] **Statisk kodanalys med CodeQL:** Merge stoppas vid fynd av nivå High eller Critical. Första körningen gav 0 fynd (2026-12-04, PR #28).
- [x] **CodeQL-regeln påslagen igen:** Den var tillfälligt avstängd och slogs på igen när PR #28 var ihopslagen (2026-12-04).
- [x] **Avsiktlig feländring i CI:** `MinAmount` ändrad till 0,40 i demo-PR #29. Pipelinen blev röd när testet för `0.49` fångade felet. Stängd utan merge, skärmdumpar sparade (2026-12-04).
- [x] **AV-12 och AV-13, sluttiden:** Bud efter sluttiden ger 409, och auktionen räknas som slut först efter sluttiden. `AuctionRules.IsEnded` med enhetstester för före, exakt vid och efter (2026-12-04, PR #30).
- [x] **Tester för användarnamn och e-post vid registrering (R-26):** Gränsvärden 50/51 och 254/255, tomt, mellanslag och fel format. Tre feländringar, där rätt test blev rött varje gång (2026-12-08, Veronica, PR #34).
- [x] **API-test: profil utan inloggning ger 401:** `UserProfileTests.GetUser_NotLoggedIn_Returns401`. Feländring: utan kontrollen blev svaret 403, och testet blev rött (2026-12-08, Veronica, PR #34).
- [x] **AV-05, varje bud måste vara minst 0,50 kr över högsta budet:** Två TDD-varv: enhetstester i `BidRulesTests` (rött → grönt) och integrationstester mot MySQL i `BidRepositoryTests` (rött → grönt). Feländring `<` → `<=` fångades av gränstestet (2026-12-08, issue #12).
- [x] **TC-15, enhetstest för tre decimaler (R-02):** `Validate_AmountWithThreeDecimals_ReturnsError` med `10.555` och `100.505`. Feländring: `decimal.Round(amount, 3)` gav två röda (2026-12-09, Veronica).
